using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    private const byte HazardTile = 14, HazardPolls = 7;
    private const int AttackSound = 7, MissileSound = 5;
    private MondainPosition _hazard;
    private int _hazardPolls;

    /// <summary>Current hazard cell, if the arena has an active hazard.</summary>
    public MondainPosition? Hazard => _hazardPolls == 0 ? null : _hazard;

    /// <summary>Readied-weapon attack; null represents dismissing the direction prompt (0a0d).</summary>
    public MondainAction Attack(OutDirection? direction) => Dispatch(() =>
    {
        IsActive = true;
        int weapon = Read(WeaponOffset);
        int range = weapon is >= 0 and < 16 ? MondainArena.WeaponRange(weapon) : 0;
        Print(MondainText.AttackWith);
        Print(MondainArena.WeaponShortName(weapon) ?? string.Empty);
        if (range <= 0)
        {
            Line(MondainText.WeaponQuestion);
            Play(1); // 0a55.
            return MondainAction.Cancelled;
        }

        Print(MondainText.Colon);
        if (direction is null)
        {
            Line(MondainText.Nothing);
            return MondainAction.Cancelled;
        }

        Line(Direction(direction.Value));
        return Trace(
            direction.Value,
            AttackSound,
            range,
            Roll(2, Read(StrengthOffset) + weapon * 3),
            Read(AgilityOffset) + 50);
    });

    private MondainAction Trace(
        OutDirection direction,
        int sound,
        int range,
        int damage,
        int accuracy)
    {
        var point = Player;
        Play(sound); // 0831 plays the projectile sound before the trace.
        for (int distance = 0; distance < range; distance++)
        {
            point = Step(point, direction);
            if (!point.IsInside)
            {
                break;
            }

            // Only tile 2 stops a projectile (0831); boss occupancy promotes floor to tile 2.
            if (TileAt(point) == 2 || (TileAt(point) == MondainArena.Floor && point == Boss))
            {
                if (Roll(1, 100) > accuracy)
                {
                    break;
                }

                ChangeBossHealth(-damage);
                Print(MondainText.HitMondain);
                PrintNumber(damage);
                Line(MondainText.Damage);
                Play(2);
                return MondainAction.Hit;
            }

            if (!point.IsTraceInterior)
            {
                break;
            }
        }

        Line(MondainText.Missed);
        return MondainAction.Missed;
    }

    // 19c8 attempts one animated hazard while active, with up to 100 draws for a floor cell.
    private void TrySpawnHazard()
    {
        if (!IsActive || _hazardPolls != 0 || Roll(1, 200) >= 36)
        {
            return;
        }

        for (int attempt = 0; attempt < 100; attempt++)
        {
            var target = new MondainPosition(
                (Roll(1, 255) + Roll(1, 255)) % MondainArena.Width,
                (Roll(1, 255) + Roll(1, 255)) % MondainArena.Height);
            if (TileAt(target) != MondainArena.Floor)
            {
                continue;
            }

            if (target.X != Boss.X && target.X != Player.X && target.Y != Boss.Y && target.Y != Player.Y)
            {
                _hazard = target;
                _hazardPolls = HazardPolls;
                _tiles[target.Index] = HazardTile;
            }

            return;
        }
    }

    // 1477 runs once per main-loop poll and once per poll inside a direction prompt: hazard frames, gem glow, boss frame.
    private void Animate()
    {
        if (_hazardPolls > 0 && --_hazardPolls == 0)
        {
            _tiles[_hazard.Index] = MondainArena.Floor;
        }

        if (_glow != 0)
        {
            _glow += _glowStep;
            if (_glow == 1)
            {
                _glowStep = 1;
            }
            else if (_glow > 4)
            {
                _glowStep = -1;
            }
        }

        // The animated frame is added to the form's base tile; only the standing and fleeing bodies animate.
        if (Form == MondainForm.Standing)
        {
            _bossFrame = Roll(1, 200) < 100 ? 1 : 0;
        }
        else if (Form == MondainForm.Fleeing)
        {
            _bossFrame = _bossFrame == 2 ? 0 : _bossFrame + 1;
        }
    }

    // 13a3 restarts the glow after every full arena redraw (the flag at DS:204e: Get, Ready, Ztats).
    private void RedrawArena()
    {
        if (_glow != 0)
        {
            _glow = 1;
            _glowStep = 1;
        }
    }

    private void Respond()
    {
        if (!IsActive)
        {
            // 187a-189c: while dormant, one roll(1,200) below 17 prints the chanting message.
            if (Roll(1, 200) < ChantingChance)
            {
                Line(MondainText.Chanting);
            }

            return;
        }

        if (Form == MondainForm.Collapsed)
        {
            ChangeBossHealth(CollapseRecovery);
            return;
        }

        int distance = Player.DistanceTo(Boss);
        if (distance == 1 && Form == MondainForm.Standing)
        {
            // 1664: "Attacked by Mondain!" precedes the hit roll.
            Line(MondainText.Attacked);
            Play(3);
            if (Roll(1, 255) <= (185 - Read(StaminaOffset) / 2 + Read(ArmourOffset) * 8) * 2)
            {
                HitPlayer(Health / 32 + Roll(1, 20));
            }
            else
            {
                Line(MondainText.Missed);
            }
        }
        else if (distance < SpellReach && Roll(1, 255) < 128 && Form == MondainForm.Standing)
        {
            EnemyCast();
        }
        else
        {
            MoveBoss();
        }
    }

    private void EnemyCast()
    {
        bool landed;
        Print(MondainText.Casts);
        switch (Roll(1, 238) % 3)
        {
            case 0:
                Line(MondainText.MagicMissile);
                Play(5);
                landed = Roll(1, 255) < (195 - (Read(WisdomOffset) + Read(IntelligenceOffset) / 2)) * 2;
                if (landed)
                {
                    HitPlayer(Roll(1, 100));
                }

                break;
            case 1:
                Line(MondainText.MindBlaster);
                Play(5);
                landed = Roll(1, 200) > 140;
                if (landed)
                {
                    Line(MondainText.StatsReduced);
                    for (int offset = StrengthOffset; offset <= IntelligenceOffset; offset += sizeof(short))
                    {
                        int stat = Read(offset);
                        Write(offset, stat - (stat >= 17 ? stat / 8 : stat > 1 ? 2 : 0));
                    }
                }

                break;
            default:
                Line(MondainText.PsionicShock);
                Flash(5);
                landed = Roll(1, 200) > 140;
                if (landed)
                {
                    int damage = Health / 32;
                    HitPlayer(damage > 255 ? damage - 254 : damage);
                }

                break;
        }

        if (!landed)
        {
            Line(MondainText.Missed);
        }
    }

    // 161e: "Hit! n damage!", then the hit points are reduced and redrawn.
    private void HitPlayer(int damage)
    {
        Print(MondainText.HitPlayer);
        PrintNumber(damage);
        Line(MondainText.Damage);
        Play(2);
        DamagePlayer(damage);
    }

    private void MoveBoss()
    {
        int x = Math.Sign(Boss.X - Player.X), y = Math.Sign(Boss.Y - Player.Y);
        if (Form == MondainForm.Fleeing)
        {
            x = x == 0 ? Math.Sign(Roll(1, 255) - 128) : x;
            y = y == 0 ? Math.Sign(Roll(1, 255) - 128) : y;
        }

        var horizontal = Boss with { X = Boss.X + x };
        var vertical = Boss with { Y = Boss.Y + y };
        bool moved = (Roll(1, 255) & 1) == 0
            ? TryMoveBoss(horizontal) || TryMoveBoss(vertical)
            : TryMoveBoss(vertical) || TryMoveBoss(horizontal);
        if (!moved && Form == MondainForm.Fleeing)
        {
            ChangeBossHealth(CorneredRecovery);
        }
    }

    private bool TryMoveBoss(MondainPosition target)
    {
        if (!target.IsInside || TileAt(target) != MondainArena.Floor)
        {
            return false;
        }

        _tiles[Boss.Index] = MondainArena.Floor;
        Boss = target;
        return true;
    }

    private void ChangeBossHealth(int delta) => BossHealth = unchecked((short)(BossHealth + delta));
}
