using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private const int PrayerSpell = 0, MissileSpell = 3, KillSpell = 10, SpellFailureSound = 6;
    private const int PrayerFloor = 15, PrayerBanishChance = 25, ClericClass = 1, CastBonus = 50, KillDamage = 9999;
    private const int FirstMonsterTile = 0x13;

    private int _castSpell = -1;

    /// <summary>Whether the pending direction prompt belongs to an outdoor spell.</summary>
    public bool IsCasting => _castSpell >= 0;

    /// <summary>The command line of the last C)ast step (19ff: DS:038e plus the spell name, or DS:0385).</summary>
    public string CastLine
    {
        get => CommandLine;
        private set => CommandLine = value;
    }

    /// <summary>
    /// Starts C)ast in a town, a castle or outdoors (cmd_cast, 19ff), optionally with a direction for
    /// Magic Missile and Kill. A dungeon casts through <see cref="NavigateDungeon"/>.
    /// </summary>
    public OutCastResult BeginCast(OutDirection? direction = null)
    {
        if (!CanDispatch || Zone == OutZone.Dungeon)
        {
            return OutCastResult.Unavailable;
        }

        BeforeKeyCommand();
        if (Zone != OutZone.Overworld)
        {
            CastLine = Text(OutText.CastDash) + Text(OutText.PrayerIgnored); // DS:0385 and DS:034c.
            Play(SpellFailureSound);
            AfterCommand();
            return OutCastResult.NoEffect;
        }

        int spell = _record.Inventory.Readied(OutItemKind.Spell);
        CastLine = Text(OutText.CastWord) + _itemNames.Get(OutItemKind.Spell, spell);
        if (spell == PrayerSpell)
        {
            var prayer = Pray();
            AfterCommand();
            return prayer;
        }

        if (_record.Inventory.Owned(OutItemKind.Spell, spell) == 0)
        {
            _turnMessages.Add(Text(OutText.UsedUp)); // DS:0394.
            Play(SpellFailureSound);
            AfterCommand();
            return OutCastResult.UsedUp;
        }

        _record.Inventory.ChangeOwned(OutItemKind.Spell, spell, -1);
        if (spell is not (MissileSpell or KillSpell))
        {
            _turnMessages.Add(Text(OutText.DungeonSpellOnly)); // DS:03af.
            Play(SpellFailureSound);
            AfterCommand();
            return OutCastResult.DungeonSpellOnly;
        }

        CastLine += Text(OutText.ColonSpace); // 18fc prints DS:0237 and waits for the direction.
        _polls = 0;
        IsAiming = true;
        _castSpell = spell;
        return direction is null ? OutCastResult.AwaitingDirection : FinishCast(direction);
    }

    /// <summary>Completes the pending spell. A null direction is any other key: the charge is returned.</summary>
    public OutCastResult FinishCast(OutDirection? direction) => IsAiming && IsCasting
        ? CompleteCast(direction, timedOut: false)
        : OutCastResult.Unavailable;

    private OutCastResult CompleteCast(OutDirection? direction, bool timedOut)
    {
        int spell = _castSpell;
        IsAiming = false;
        _castSpell = -1;
        var result = ResolveSpell(
            spell,
            direction is >= OutDirection.West and <= OutDirection.South and var aim ? aim : null,
            timedOut);
        AfterCommand();
        return result;
    }

    // 18fc after the direction: b9b9 returns zero on the 1500-poll timeout, which passes the "< 5" test, but 0cf3's
    // direction-zero offsets are undefined, so no ray is invented.
    private OutCastResult ResolveSpell(int spell, OutDirection? aim, bool timedOut)
    {
        if (aim is not { } direction && !timedOut)
        {
            CastLine += Text(OutText.Nothing); // DS:01e9; the charge is returned.
            _record.Inventory.ChangeOwned(OutItemKind.Spell, spell, 1);
            return OutCastResult.Nothing;
        }

        CastLine += _itemNames.DirectionName(aim is { } named ? (int)named : 0);
        string incantation = Text(spell == MissileSpell ? OutText.MissileIncantation : OutText.KillIncantation); // DS:0360, DS:0371.
        int damage = KillDamage;
        if (spell == MissileSpell)
        {
            // 12f2: random(1, Intelligence), scaled by the readied weapon.
            if (!_survival.Random.TryDamage(1, _record.Intelligence, out damage))
            {
                return OutCastResult.Stalled;
            }

            damage = DungeonRun.MissileDamage(damage, _record.Weapon);
        }

        bool succeeds = _record.Class == ClericClass
            || _survival.Random.Next(1, 100) < _record.Wisdom + CastBonus;
        if (!succeeds)
        {
            _turnMessages.Add(incantation + Text(OutText.SpellFailed)); // DS:032a.
            Play(SpellFailureSound);
            return OutCastResult.Failed;
        }

        Play(SpellSound);
        _turnMessages.Add(incantation);
        if (aim is not { } ray)
        {
            return OutCastResult.NoTarget;
        }

        return _survival.CastRay(ray, _waterPhase, _turnMessages, Play, damage) switch
        {
            OutAttackResult.Hit => OutCastResult.Hit,
            OutAttackResult.Killed => OutCastResult.Killed,
            _ => OutCastResult.NoTarget
        };
    }

    // 1769 outdoors: raise hit points, then food, to 15, otherwise a 25% chance to remove a nearby monster.
    private OutCastResult Pray()
    {
        _turnMessages.Add(_itemNames.Incantation(PrayerSpell));
        if (_record.HitPoints < PrayerFloor)
        {
            _record.SetVitals(PrayerFloor, _record.Food);
            return Blessed();
        }

        if (_record.Food < PrayerFloor)
        {
            _record.SetVitals(_record.HitPoints, PrayerFloor);
            return Blessed();
        }

        if (_survival.Random.Next(1, 100) < PrayerBanishChance && BanishNearbyMonster())
        {
            _turnMessages.Add(Text(OutText.MonsterRemoved)); // DS:033b.
            Play(SpellSound);
            return OutCastResult.Banished;
        }

        _turnMessages.Add(Text(OutText.PrayerIgnored)); // DS:034c.
        Play(SpellFailureSound);
        return OutCastResult.PrayerIgnored;
    }

    private OutCastResult Blessed()
    {
        _turnMessages.Add(Text(OutText.ShazamSpaced)); // DS:0332.
        Play(SpellSound);
        return OutCastResult.Blessed;
    }

    // 8194 reaches one square, or three for the tiles 0x17, 0x19, 0x1f and 0x2f. The first monster in range goes.
    private bool BanishNearbyMonster()
    {
        for (int index = 1; index < _record.Objects.Count; index++)
        {
            var item = _record.Objects[index];
            int reach = item.Tile is 0x17 or 0x19 or 0x1f or 0x2f ? 3 : 1;
            int distance = Math.Max(
                Math.Abs(_record.Position.X - item.Position.X),
                Math.Abs(_record.Position.Y - item.Position.Y));
            if (item.Tile >= FirstMonsterTile && distance <= reach)
            {
                _record.RemoveObjectAt(item.Position);
                return true;
            }
        }

        return false;
    }
}
