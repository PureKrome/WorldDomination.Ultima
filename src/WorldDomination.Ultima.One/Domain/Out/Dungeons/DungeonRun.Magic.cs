namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed partial class DungeonRun
{
    private const int Prayer = 0, OpenSpell = 1, UnlockSpell = 2, Missile = 3, Steal = 4;
    private const int LadderDown = 5, LadderUp = 6, Blink = 7, Create = 8, Destroy = 9, Kill = 10;
    private const int ThiefClass = 3, CoffinAmbush = 104, TrapRoll = 75, MissileRange = 5;
    private const int Incantations = 0x2b56, RefusalSound = 1, TrapSound = 2, SpellSuccessSound = 5, SpellFailureSound = 6;

    private static bool OpenOrLadder(DungeonCell cell) =>
        cell is DungeonCell.Open or DungeonCell.LadderUp or DungeonCell.LadderDown;

    internal DungeonCommandResult Open(OutRecord record, List<string> messages)
    {
        if (Grid.ItemAt(Position) != DungeonLevel.Coffin)
        {
            Sound(RefusalSound); // 59d7: " coffin - none here!" and sound 1.
            return DungeonCommandResult.NothingToOpen;
        }

        var ahead = Ahead();
        if (_random.Next(1, 255) < CoffinAmbush
            && Grid.MonsterAt(ahead) == DungeonLevel.Empty
            && Grid.TerrainAt(ahead) is not (DungeonCell.Wall or DungeonCell.SecretDoor))
        {
            // 59d7 can select the ambush branch on a door or field, where 58f8 spawns nothing and prints nothing.
            if (!OpenOrLadder(Grid.TerrainAt(ahead)))
            {
                return DungeonCommandResult.AmbushBlocked;
            }

            Populate(
                Grid,
                ahead,
                bounded: true);
            // 58f8 prints nothing; the monster simply appears.
            return DungeonCommandResult.Ambushed;
        }

        return Loot(record, messages);
    }

    internal DungeonCommandResult Unlock(OutRecord record, List<string> messages)
    {
        int roll = _random.Next(1, TrapRoll);
        if (Grid.ItemAt(Position) != DungeonLevel.Chest)
        {
            Sound(RefusalSound); // 7b63: " chest - none here!" and sound 1.
            return DungeonCommandResult.NothingToOpen;
        }

        if (record.Agility < roll && record.Class != ThiefClass)
        {
            messages.Add(_data.Text(OutText.SetOffTrap));
            Sound(TrapSound);
            record.SetVitals(record.HitPoints - Level, record.Food);
            return DungeonCommandResult.Trapped;
        }

        return Loot(record, messages);
    }

    private DungeonCommandResult Loot(OutRecord record, List<string> messages)
    {
        Grid.SetItem(Position, 0);
        AwardCoins(record, _random.Next(3, Level * Level + 9), messages);
        return DungeonCommandResult.Looted;
    }

    internal DungeonCommandResult Cast(OutRecord record, List<string> messages)
    {
        int spell = record.Inventory.Readied(OutItemKind.Spell);
        if (spell is < Prayer or > Kill)
        {
            return DungeonCommandResult.SpellFailed;
        }

        if (spell == Prayer)
        {
            // 1769: the command line ends, DS:2b56[0] is printed on its own line, then a random spell takes effect.
            messages.Add(_data.Executable.TableText(Incantations, Prayer));
            spell = _random.Next(1, Kill);
            spell = spell == Steal ? LadderDown : spell;
        }
        else if (record.Inventory.Owned(OutItemKind.Spell, spell) == 0)
        {
            Sound(SpellFailureSound); // 19ff: DS:0394 and sound 6.
            messages.Add(_data.Text(OutText.UsedUp));
            return DungeonCommandResult.NoSpell;
        }
        else
        {
            record.Inventory.ChangeOwned(
                OutItemKind.Spell,
                spell,
                -1);
        }

        var result = ApplySpell(
            record,
            messages,
            spell);
        // 13a8: a failed effect plays 6; any other effect plays 5 except the attack spells, whose hit plays it in 0953.
        switch (result)
        {
            case DungeonCommandResult.SpellFailed:
                Sound(SpellFailureSound);
                messages.Add(_data.Text(OutText.SpellFailed)); // 13a8: DS:032a.
                break;
            case DungeonCommandResult.Missed or DungeonCommandResult.Hit or DungeonCommandResult.Killed
                or DungeonCommandResult.StalledRoll:
                break;
            default:
                Sound(SpellSuccessSound);
                break;
        }

        return result;
    }

    private DungeonCommandResult ApplySpell(
        OutRecord record,
        List<string> messages,
        int spell)
    {
        var ahead = Ahead();
        switch (spell)
        {
            case OpenSpell when Grid.ItemAt(Position) == DungeonLevel.Coffin:
            case UnlockSpell when Grid.ItemAt(Position) == DungeonLevel.Chest:
                // 13a8 names the container, then 1351 prints DS:02d8 and the loot.
                messages.Add(_data.Text(spell == OpenSpell ? OutText.Coffin : OutText.Chest) + _data.Text(OutText.Opened));
                return Loot(record, messages);
            case Missile:
                return MagicMissile(record, messages);
            case LadderDown when Level < DungeonLevel.Bottom:
            case LadderUp:
                return MakeLadder(spell == LadderUp, messages);
            case Blink:
                return Teleport(messages);
            case Create when Grid.TerrainAt(ahead) == DungeonCell.Open
                && Grid.MonsterAt(ahead) == DungeonLevel.Empty && Grid.ItemAt(ahead) == 0:
                Grid[ahead.X, ahead.Y] = DungeonCell.Field;
                messages.Add(_data.Text(OutText.FieldCreated));
                return DungeonCommandResult.FieldCreated;
            case Destroy when Grid.TerrainAt(ahead) == DungeonCell.Field:
                Grid[ahead.X, ahead.Y] = DungeonCell.Open;
                messages.Add(_data.Text(OutText.FieldDestroyed));
                return DungeonCommandResult.FieldDestroyed;
            case Kill when Grid.MonsterAt(ahead) != DungeonLevel.Empty:
                return Hit(
                    record,
                    ahead,
                    101,
                    10000,
                    SpellSuccessSound,
                    messages);
            case Steal:
                // 13a8 has no Steal effect and falls through to the success sound.
                return DungeonCommandResult.NoSpellEffect;
            default:
                return DungeonCommandResult.SpellFailed;
        }
    }

    private DungeonCommandResult MagicMissile(OutRecord record, List<string> messages)
    {
        if (FindTarget(MissileRange) is not { } target)
        {
            return DungeonCommandResult.SpellFailed;
        }

        if (!_random.TryDamage(
            1,
            record.Intelligence,
            out int damage))
        {
            return DungeonCommandResult.StalledRoll;
        }

        damage = MissileDamage(damage, record.Weapon);
        return Hit(
            record,
            target,
            101,
            damage,
            SpellSuccessSound,
            messages);
    }

    // 12f2: the rolled damage is scaled by the readied weapon (8 x1.5, 9 x2, 10 and 11 x3).
    internal static int MissileDamage(int damage, int weapon) => weapon switch
    {
        8 => damage * 3 / 2,
        9 => damage * 2,
        10 or 11 => damage * 3,
        _ => damage
    };

    private DungeonCommandResult MakeLadder(bool up, List<string> messages)
    {
        var (x, y) = Position;
        if (Current == DungeonCell.Field || ((x | y) & 1) == 0)
        {
            return DungeonCommandResult.SpellFailed;
        }

        Grid[x, y] = up ? DungeonCell.LadderUp : DungeonCell.LadderDown;
        messages.Add(_data.Text(OutText.LadderCreated));
        return DungeonCommandResult.LadderCreated;
    }

    private DungeonCommandResult Teleport(List<string> messages)
    {
        (int X, int Y) target;
        do
        {
            target = (_random.Next(1, 9), _random.Next(1, 9));
        } while (target == Position || !Grid.IsFree(target));

        Position = target;
        messages.Add(_data.Text(OutText.Teleported));
        return DungeonCommandResult.Teleported;
    }
}
