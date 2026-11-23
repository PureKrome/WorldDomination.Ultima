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

        int stock = SpellStockOffset + spell * sizeof(short);
        if (Read(stock) == 0)
        {
            return MondainAction.Unstocked;
        }

        if (spell != 0)
        {
            Write(stock, Read(stock) - 1);
        }

        return spell switch
        {
            missile when direction is { } aim && SpellWorks() && InSpellReach() => Missile(aim),
            blink when SpellWorks() => Blink(),
            create when direction is { } aim && SpellWorks() => ChangeBlock(aim, create: true),
            destroy when direction is { } aim && SpellWorks() => ChangeBlock(aim, create: false),
            kill when SpellWorks() && InSpellReach() => Kill(),
            _ => MondainAction.SpellFailed
        };
    });

    private bool SpellWorks() => Roll(1, 249) < Read(IntelligenceOffset) + 160 || Read(ClassOffset) == 1;
    private bool InSpellReach() => Player.DistanceTo(Boss) < SpellReach;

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
            5,
            damage,
            500);
    }

    private MondainAction Blink()
    {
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
        return MondainAction.SpellSucceeded;
    }

    private MondainAction Kill()
    {
        // Despite its name, this spell can strengthen Mondain (0cac).
        if (BossHealth < 15000)
        {
            ChangeBossHealth(BossHealth);
        }

        return MondainAction.SpellSucceeded;
    }
}
