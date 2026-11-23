using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>Portable command-boundary state for the time-machine encounter.</summary>
public sealed partial class MondainSession
{
    private const int HealthOffset = 0x16, FoodOffset = 0x28, WeaponOffset = 0x2a, SpellOffset = 0x2c;
    private const int StrengthOffset = 0x18, AgilityOffset = 0x1a, StaminaOffset = 0x1c;
    private const int WisdomOffset = 0x20, IntelligenceOffset = 0x22;
    private const int CoinsOffset = 0x24, ExperienceOffset = 0x26, DisplayLimit = 9999;
    private const int ArmourOffset = 0x2e, ClassOffset = 0x12, SpellStockOffset = 0x80;
    private const int RecoverThreshold = 500, CollapseRecovery = 25, CorneredRecovery = 5;
    private const int SpellReach = 7, IdlePollLimit = 1500, ChantingChance = 17, ChantingMessage = 0x5df;
    private readonly OutTransfer _departure;
    private readonly MondainArena _arena;
    private readonly Func<int, int, int> _roll;
    private readonly byte[] _record, _tiles;
    private int _idlePolls;

    private MondainSession(
        OutTransfer departure,
        MondainArena arena,
        Func<int, int, int> roll)
    {
        _departure = departure;
        _arena = arena;
        _roll = roll;
        _record = departure.Record.Bytes.ToArray();
        _tiles = arena.CopyTiles();
        Player = arena.Player;
        Boss = arena.Boss;
        BossHealth = arena.BossHealth;
        Form = arena.Form;
        IsActive = arena.Active;

        // The status draw at 45a3 normalizes these words before the first poll.
        Write(HealthOffset, Math.Clamp(Health, 0, DisplayLimit));
        Write(FoodOffset, Math.Clamp(Food, 0, DisplayLimit));
        Write(CoinsOffset, Math.Min(Read(CoinsOffset), DisplayLimit));
        Write(ExperienceOffset, Math.Min(Read(ExperienceOffset), DisplayLimit));
    }

    /// <summary>Consumes OUT's pending MONDAIN departure and an inclusive-range roll source.</summary>
    /// <remarks>The source must advance on each call, including retries when Blink searches for floor.</remarks>
    public static MondainSession Start(
        OutTransfer departure,
        MondainArena arena,
        Func<int, int, int> roll)
    {
        ArgumentNullException.ThrowIfNull(departure);
        ArgumentNullException.ThrowIfNull(arena);
        ArgumentNullException.ThrowIfNull(roll);
        return new(departure, arena, roll);
    }

    /// <summary>Starts a runtime encounter with the DOS record and local-clock RNG seed.</summary>
    public static MondainSession StartAt(
        OutTransfer departure,
        MondainArena arena,
        DateTimeOffset localTime)
    {
        ArgumentNullException.ThrowIfNull(departure);
        var random = new MondainRandom(MondainRandom.Seed(departure.Record.Bytes, localTime));
        return Start(
            departure,
            arena,
            random.Next);
    }

    public MondainPosition Player { get; private set; }
    public MondainPosition Boss { get; private set; }
    // 13a3 draws boss base tile plus the animation frame; the host uses the base frame.
    public int BossTile => Form switch
    {
        MondainForm.Standing => 2,
        MondainForm.Fleeing => 11,
        _ => 4
    };
    public int Health => Read(HealthOffset);
    public int Food => Read(FoodOffset);
    public int Experience => Read(ExperienceOffset);
    public int Coins => Read(CoinsOffset);
    public int ReadiedWeapon => Read(WeaponOffset);
    public int ReadiedSpell => Read(SpellOffset);
    public int ReadiedArmour => Read(ArmourOffset);
    public int BossHealth { get; private set; }
    public MondainForm Form { get; private set; }
    public bool IsActive { get; private set; }
    public bool GemDestroyed { get; private set; }

    /// <summary>Text the enemy turn printed after the last command, read from the executable (186f).</summary>
    public string? EnemyMessage { get; private set; }
    public MondainOutcome? Outcome { get; private set; }
    public bool AttackNeedsDirection => ReadiedWeapon is >= 0 and < 16
        && _arena.WeaponRange(ReadiedWeapon) > 0;
    public bool CastNeedsDirection => ReadiedSpell is 3 or 8 or 9
        && Read(SpellStockOffset + ReadiedSpell * sizeof(short)) != 0;

    /// <summary>Reads the terrain layer; the boss is drawn separately.</summary>
    public byte TileAt(MondainPosition position) => position.IsInside
        ? _tiles[position.Index] : throw new ArgumentOutOfRangeException(nameof(position));

    /// <summary>Substitutes Pass after 1,500 consecutive empty main-loop polls (2072).</summary>
    public bool PollWithoutKey()
    {
        if (Outcome is not null)
        {
            return false;
        }

        AdvanceHazard();
        if (++_idlePolls < IdlePollLimit)
        {
            return false;
        }

        Dispatch(() => MondainAction.Passed, polled: true);
        return true;
    }

    /// <summary>Polls within an open direction prompt without advancing the main-loop timeout (05db).</summary>
    public void PollDirectionPrompt()
    {
        if (Outcome is null)
        {
            AdvanceHazard();
        }
    }

    /// <summary>Dispatches a no-action turn.</summary>
    public MondainAction Pass() => Dispatch(() => MondainAction.Passed);

    /// <summary>Readies an owned weapon (4341); null dismisses the selection.</summary>
    public MondainAction ReadyWeapon(int? index) => Ready(
        index,
        WeaponOffset,
        0x60,
        16);

    /// <summary>Readies an owned spell (439b); null dismisses the selection.</summary>
    public MondainAction ReadySpell(int? index) => Ready(
        index,
        SpellOffset,
        SpellStockOffset,
        11);

    /// <summary>Readies owned armour (436e); null dismisses the selection.</summary>
    public MondainAction ReadyArmour(int? index) => Ready(
        index,
        ArmourOffset,
        0x54,
        6);

    /// <summary>Returns an owned item's DOS menu caption or null if it is not selectable.</summary>
    public string? ReadyOption(MondainEquipment equipment, int index)
    {
        var (stock, count) = equipment switch
        {
            MondainEquipment.Weapon => (0x60, 16),
            MondainEquipment.Armour => (0x54, 6),
            MondainEquipment.Spell => (SpellStockOffset, 11),
            _ => throw new ArgumentOutOfRangeException(nameof(equipment))
        };
        return index >= 0 && index < count && Read(stock + index * sizeof(short)) != 0
            ? _arena.ItemName(equipment, index) : null;
    }

    private MondainAction Ready(
        int? index,
        int selection,
        int stock,
        int count) => Dispatch(() =>
    {
        if (index is not int value || value < 0 || value >= count || Read(stock + value * sizeof(short)) == 0)
        {
            return MondainAction.Cancelled;
        }

        Write(selection, value);
        return MondainAction.Readied;
    });

    /// <summary>Moves into a floor cell. A wall blocks, other obstructions or the boss burn (0696).</summary>
    public MondainAction Move(OutDirection direction) => Dispatch(() =>
    {
        var target = Step(Player, direction);
        int tile = !target.IsInside || target == Boss ? 2 : TileAt(target);
        var action = tile switch
        {
            MondainArena.Floor => MovePlayer(target),
            MondainArena.Wall => MondainAction.Blocked,
            _ => Burn()
        };
        IsActive |= NearGem();
        return action;
    });

    /// <summary>Destroys the adjacent encounter gem, not one of the four entry gems (1057).</summary>
    public MondainAction Get() => Dispatch(() =>
    {
        if (!NearGem())
        {
            return MondainAction.NoGem;
        }

        IsActive = true;
        GemDestroyed = true;
        _tiles[MondainArena.GemPosition.Index] = MondainArena.Floor;
        // IMUL's low word is sign-extended by CWD before IDIV.
        DamagePlayer(unchecked((short)(Health * 3)) / 4);
        return MondainAction.GemDestroyed;
    });

    private bool NearGem() => !GemDestroyed
        && Math.Abs(Player.X - MondainArena.GemPosition.X) <= 1
        && Math.Abs(Player.Y - MondainArena.GemPosition.Y) <= 1
        && Player != MondainArena.GemPosition;

    private MondainAction MovePlayer(MondainPosition target)
    {
        _tiles[Player.Index] = MondainArena.Floor;
        Player = target;
        _tiles[target.Index] = MondainArena.PlayerTile;
        return MondainAction.Moved;
    }

    private MondainAction Burn()
    {
        int damage = Health / 10;
        DamagePlayer(damage == 0 ? 1 : damage);
        return MondainAction.Burned;
    }

    private MondainAction Dispatch(Func<MondainAction> command, bool polled = false)
    {
        if (Outcome is not null)
        {
            return MondainAction.Ignored;
        }

        _idlePolls = 0;
        EnemyMessage = null;
        if (!polled)
        {
            AdvanceHazard();
        }

        var action = command();
        bool wonByGet = action == MondainAction.GemDestroyed && Form == MondainForm.Collapsed;
        TrySpawnHazard();
        // 19c8 updates form before the victory check, then 186f precedes the loss check.
        Form = BossHealth switch
        {
            <= 0 => MondainForm.Collapsed,
            <= RecoverThreshold => MondainForm.Fleeing,
            _ => MondainForm.Standing
        };
        if (wonByGet || (GemDestroyed && Form == MondainForm.Collapsed))
        {
            Outcome = new MondainOutcome.Victory();
            return action;
        }

        Respond();
        if (Health <= 0 || Food <= 0)
        {
            Write(HealthOffset, 0);
            Write(FoodOffset, 0);
            Outcome = new MondainOutcome.Defeat(_departure with { Record = new PlayerRecord(_record) });
        }

        return action;
    }

    private static MondainPosition Step(MondainPosition point, OutDirection direction) => direction switch
    {
        OutDirection.West => point with { X = point.X - 1 },
        OutDirection.East => point with { X = point.X + 1 },
        OutDirection.North => point with { Y = point.Y - 1 },
        OutDirection.South => point with { Y = point.Y + 1 },
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    private int Read(int offset) => BinaryPrimitives.ReadInt16LittleEndian(_record.AsSpan(offset));
    private void Write(int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(_record.AsSpan(offset), unchecked((short)value));

    // 161e subtracts a DOS word and refreshes HP (4437 clamps the displayed word).
    private void DamagePlayer(int damage) =>
        Write(HealthOffset, Math.Clamp((int)unchecked((short)(Health - damage)), 0, DisplayLimit));

    private int Roll(int minimum, int maximum)
    {
        // 4069 caps the unsigned upper argument. Equal bounds return the sole admissible result.
        maximum = Math.Min((int)unchecked((ushort)maximum), 255);
        // With an inverted range, the unsigned difference exceeds the 10-bit sample; AL wraps.
        return maximum < minimum ? (_roll(0, 255) + minimum) & 255
            : maximum == minimum ? minimum
            : _roll(minimum, maximum);
    }
}
