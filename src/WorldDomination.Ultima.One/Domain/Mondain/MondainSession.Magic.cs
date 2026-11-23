using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    /// <summary>Casts the readied spell, consuming a stocked nonzero spell before resolving it (0ed3).</summary>
    public MondainAction Cast(OutDirection? direction = null) => Dispatch(() =>
    {
        const int missile = 3, blink = 7, create = 8, destroy = 9, kill = 10;
        int spell = Read(SpellOffset);
        if (spell is < 0 or > kill)
        {
            return MondainAction.SpellFailed;
        }

        Print(MondainText.Cast);
        Print(MondainArena.SpellName(spell) ?? string.Empty);
        int stock = SpellStockOffset + spell * sizeof(short);
        if (Read(stock) == 0)
        {
            Line(MondainText.Empty);
            Line(MondainText.UsedUp);
            Play(6); // 0f1e.
            return MondainAction.Unstocked;
        }

        if (spell != 0)
        {
            Write(stock, Read(stock) - 1);
        }

        var action = spell switch
        {
            missile => CastMissile(direction),
            blink => CastSpell(Blink),
            create => CastAimed(direction, create: true),
            destroy => CastAimed(direction, create: false),
            kill => CastSpell(Kill),
            _ => MondainAction.SpellFailed
        };
        if (action == MondainAction.SpellFailed)
        {
            // 0e56 prints this after any handler that returned zero, and for spells with no handler (0ed3).
            if (spell is not (missile or blink or create or destroy or kill))
            {
                // 0f50 prints the failure itself and then plays sound 6.
                Line(MondainText.Empty);
                Line(MondainText.Failed);
                Play(6);
            }
            else
            {
                Play(6); // 0e56 plays sound 6 before "Failed!".
                Line(MondainText.Failed);
            }
        }

        return action;
    });

    private bool SpellWorks() => Roll(1, 249) < Read(IntelligenceOffset) + 160 || Read(ClassOffset) == 1;
    private bool InSpellReach() => Player.DistanceTo(Boss) < SpellReach;

    // 0d88 and 0cac end the "Cast <spell>" line, then resolve; a failed roll leaves 0e56 to print "Failed!".
    private MondainAction CastSpell(Func<MondainAction> effect)
    {
        Line(MondainText.Empty);
        return effect();
    }

    // 0b07 and 0be4: the direction prompt comes before the success roll, and a refused direction is not a failure.
    private MondainAction CastAimed(OutDirection? direction, bool create)
    {
        Print(MondainText.Colon);
        if (direction is not { } aim)
        {
            Line(MondainText.Nothing);
            Play(6); // 0b31 and 0c0e.
            return MondainAction.Cancelled;
        }

        Line(Direction(aim));
        return SpellWorks() ? ChangeBlock(aim, create) : MondainAction.SpellFailed;
    }

    // 0d08: a refused direction prints "nothing" and still falls into 0e56's "Failed!".
    private MondainAction CastMissile(OutDirection? direction)
    {
        Print(MondainText.Colon);
        if (direction is not { } aim)
        {
            Line(MondainText.Nothing);
            Play(6); // 0d32, then 0e56 plays it again with "Failed!".
            return MondainAction.SpellFailed;
        }

        Line(Direction(aim));
        return SpellWorks() && InSpellReach() ? Missile(aim) : MondainAction.SpellFailed;
    }

    private MondainAction Missile(OutDirection direction)
    {
        int damage = Roll(2, Read(IntelligenceOffset));
        damage = Read(WeaponOffset) switch
        {
            8 => damage * 3 / 2,
            9 => damage * 2,
            10 or 11 => damage * 3,
            _ => damage
        };
        return Trace(
            direction,
            MissileSound,
            5,
            damage,
            500);
    }

    private MondainAction Blink()
    {
        if (!SpellWorks())
        {
            return MondainAction.SpellFailed;
        }

        // 0d88 retries until it finds floor; a fully occupied synthetic grid cannot succeed.
        if (!_tiles.Contains(MondainArena.Floor))
        {
            return MondainAction.SpellFailed;
        }

        MondainPosition target;
        do
        {
            target = new(Roll(1, 255) % MondainArena.Width, Roll(1, 255) % MondainArena.Height);
        }
        while (TileAt(target) != MondainArena.Floor);

        MovePlayer(target);
        Play(5);
        Line(MondainText.Done);
        return MondainAction.SpellSucceeded;
    }

    private MondainAction ChangeBlock(OutDirection direction, bool create)
    {
        var target = Step(Player, direction);
        if (!target.IsInside || (create
            ? TileAt(target) != MondainArena.Floor || target.X == Boss.X || target.Y == Boss.Y
            : TileAt(target) != MondainArena.Block))
        {
            return MondainAction.SpellFailed;
        }

        _tiles[target.Index] = create ? MondainArena.Block : MondainArena.Floor;
        Play(5);
        Line(MondainText.Done);
        return MondainAction.SpellSucceeded;
    }

    private MondainAction Kill()
    {
        if (!SpellWorks() || !InSpellReach())
        {
            return MondainAction.SpellFailed;
        }

        // Despite its name, this spell can strengthen Mondain (0cac).
        Line(MondainText.Interficio);
        Line(MondainText.SpellDoth);
        Line(MondainText.SpellStronger);
        if (BossHealth < 15000)
        {
            ChangeBossHealth(BossHealth);
        }

        Play(5);
        return MondainAction.SpellSucceeded;
    }
}
