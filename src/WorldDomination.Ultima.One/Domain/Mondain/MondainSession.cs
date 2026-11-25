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
    private const int SpellReach = 7, IdlePollLimit = 1500, ChantingChance = 17;
    private const int ReadyPollLimit = 1500;
    private readonly OutTransfer _departure;
    private readonly MondainArena _arena;
    private readonly Func<int, int, int> _roll;
    private readonly byte[] _record, _tiles;
    private int _idlePolls, _readyPolls, _glow, _glowStep, _bossFrame;
    private bool _turnPending;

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
    // 1477 and 13a3 draw the form's base tile (DS:0240) plus the animation frame (DS:0242).
    public int BossTile => Form switch
    {
        MondainForm.Standing => 2,
        MondainForm.Fleeing => 11,
        _ => 4
    } + _bossFrame;

    /// <summary>The tile DOS has on screen at a cell: the arena tile with the animation frames drawn by 1477.</summary>
    public int DisplayTileAt(MondainPosition position)
    {
        if (position == Boss)
        {
            return BossTile;
        }

        if (_hazardPolls != 0 && position == _hazard)
        {
            // Frame n of the seven polls is tile 14 + n; the first poll draws frame 0 and the last one erases it.
            return HazardTile + Math.Max(0, HazardPolls - 1 - _hazardPolls);
        }

        return _glow != 0 && !GemDestroyed && position == MondainArena.GemPosition ? _glow + 5 : TileAt(position);
    }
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

    /// <summary>DS:0190, set by the first approach to the gem or by H)yperjump; zero lets proximity wake Mondain.</summary>
    public bool GemLit => _glow != 0;
    public MondainOutcome? Outcome { get; private set; }

    /// <summary>The victory sequence once Outcome is Victory; null before.</summary>
    public MondainEnding? Ending { get; private set; }

    /// <summary>The box 12ec draws over the arena when the player is defeated.</summary>
    public MondainDialog DefeatDialog => MondainArena.DeathDialog();
    public bool AttackNeedsDirection => ReadiedWeapon is >= 0 and < 16
        && MondainArena.WeaponRange(ReadiedWeapon) > 0;
    public bool CastNeedsDirection => ReadiedSpell is 3 or 8 or 9
        && Read(SpellStockOffset + ReadiedSpell * sizeof(short)) != 0;

    /// <summary>Reads the terrain layer; the boss is drawn separately.</summary>
    public byte TileAt(MondainPosition position) => position.IsInside
        ? _tiles[position.Index] : throw new ArgumentOutOfRangeException(nameof(position));

    /// <summary>
    /// Gets what the next empty main-loop poll waits (1b46): the lit gem (<c>DS:0190</c> nonzero, tested at 1b78)
    /// swaps the third BIOS tick for four retraces.
    /// </summary>
    public MondainPollWait PollWait => GemLit ? MondainPollWait.Lit : MondainPollWait.Dark;

    /// <summary>Substitutes Pass after 1,500 consecutive empty main-loop polls (2072).</summary>
    public bool PollWithoutKey()
    {
        if (Outcome is not null)
        {
            return false;
        }

        Animate();
        if (++_idlePolls < IdlePollLimit)
        {
            return false;
        }

        Dispatch(PassCommand, polled: true);
        return true;
    }

    /// <summary>Polls within an open direction prompt without advancing the main-loop timeout (05db).</summary>
    public void PollDirectionPrompt()
    {
        if (Outcome is null)
        {
            Animate();
        }
    }

    /// <summary>Starts the R command's wait for the item class key (43c8 calls 4161).</summary>
    public void StartReadyPrompt() => _readyPolls = 0;

    /// <summary>
    /// One empty poll of the class-key wait (4161: up to 1,500 polls of 4127, three ticks each). Returns true on the
    /// 1,500th, when the wait returns 0 and 43c8 prints "nothing"; the host then calls <see cref="CancelReady" />.
    /// </summary>
    public bool PollReadyClass() => Outcome is null && ++_readyPolls >= ReadyPollLimit;

    /// <summary>Dispatches a no-action turn.</summary>
    public MondainAction Pass() => Dispatch(PassCommand);

    private MondainAction PassCommand()
    {
        Line(MondainText.Pass);
        return MondainAction.Passed;
    }

    /// <summary>Readies an owned weapon (4341); null dismisses the selection.</summary>
    public MondainAction ReadyWeapon(int? index) => Ready(
        MondainEquipment.Weapon,
        index,
        WeaponOffset,
        0x60,
        16);

    /// <summary>Readies an owned spell (439b); null dismisses the selection.</summary>
    public MondainAction ReadySpell(int? index) => Ready(
        MondainEquipment.Spell,
        index,
        SpellOffset,
        SpellStockOffset,
        11);

    /// <summary>Readies owned armour (436e); null dismisses the selection.</summary>
    public MondainAction ReadyArmour(int? index) => Ready(
        MondainEquipment.Armour,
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
            ? MondainArena.ItemName(equipment, index) : null;
    }

    private MondainAction Ready(
        MondainEquipment equipment,
        int? index,
        int selection,
        int stock,
        int count) => Dispatch(() =>
    {
        // 420b prints the class word, then the name of the chosen item, or of the current one if the key is unusable.
        Print(ReadyPromptFor(equipment));
        if (index is not int value || value < 0 || value >= count || Read(stock + value * sizeof(short)) == 0)
        {
            Line(MondainArena.ItemName(equipment, Read(selection)) ?? string.Empty);
            RedrawArena();
            return MondainAction.Cancelled;
        }

        Write(selection, value);
        Line(MondainArena.ItemName(equipment, value) ?? string.Empty);
        RedrawArena();
        return MondainAction.Readied;
    });

    /// <summary>Moves into a floor cell. A wall blocks, other obstructions or the boss burn (0696).</summary>
    public MondainAction Move(OutDirection direction) => Dispatch(() =>
    {
        var target = Step(Player, direction);
        int tile = !target.IsInside || target == Boss ? 2 : TileAt(target);
        var action = tile switch
        {
            MondainArena.Floor => MovePlayer(target, direction),
            MondainArena.Wall => Block(),
            _ => Burn()
        };
        // 0696 wakes Mondain only the first time the gem is approached, and never after H)yperjump lit it.
        if (NearGem() && _glow == 0)
        {
            _glow = 1;
            IsActive = true;
        }

        return action;
    });

    private MondainAction Block()
    {
        Line(MondainText.Blocked);
        Play(0);
        return MondainAction.Blocked;
    }

    /// <summary>Destroys the adjacent encounter gem, not one of the four entry gems (1057).</summary>
    public MondainAction Get() => Dispatch(() =>
    {
        Print(MondainText.GetGem);
        if (!NearGem())
        {
            Line(MondainText.NothingHere);
            Play(1);
            return MondainAction.NoGem;
        }

        IsActive = true;
        GemDestroyed = true;
        _glow = 0;
        _tiles[MondainArena.GemPosition.Index] = MondainArena.Floor;
        // IMUL's low word is sign-extended by CWD before IDIV.
        int damage = unchecked((short)(Health * 3)) / 4;
        Print(MondainText.Ellipsis);
        PrintNumber(damage);
        Line(MondainText.Damage);
        for (int hit = 0; hit < 5; hit++)
        {
            Play(2); // 1057 plays five hit sounds before "The Gem is DESTROYED!".
        }

        Line(MondainText.GemDestroyed);
        DamagePlayer(damage);
        return MondainAction.GemDestroyed;
    });

    private bool NearGem() => !GemDestroyed
        && Math.Abs(Player.X - MondainArena.GemPosition.X) <= 1
        && Math.Abs(Player.Y - MondainArena.GemPosition.Y) <= 1
        && Player != MondainArena.GemPosition;

    private MondainAction MovePlayer(MondainPosition target, OutDirection? direction = null)
    {
        if (direction is { } heading)
        {
            Line(Direction(heading));
        }

        _tiles[Player.Index] = MondainArena.Floor;
        Player = target;
        _tiles[target.Index] = MondainArena.PlayerTile;
        if (direction is not null)
        {
            Play(4); // 0696 steps with sound 4; Blink (0d88) plays its own.
        }

        return MondainAction.Moved;
    }

    private MondainAction Burn()
    {
        int damage = Health / 10;
        damage = damage == 0 ? 1 : damage;
        Play(0);
        Print(MondainText.Burned);
        PrintNumber(damage);
        Line(MondainText.Damage);
        Flash(2);
        DamagePlayer(damage);
        return MondainAction.Burned;
    }

    private MondainAction Dispatch(Func<MondainAction> command, bool polled = false)
    {
        ResumeAfterZtats();
        if (Outcome is not null)
        {
            return MondainAction.Ignored;
        }

        _idlePolls = 0;
        _messages.Clear();
        _flashSound = null;
        Stats = null;
        if (!polled)
        {
            Animate();
        }

        var action = command();
        if (action == MondainAction.Ztats)
        {
            // 21d4 shows the inventory screens (478e) before the redraw (21f9), 19c8 and the enemy turn (186f).
            _turnPending = true;
            return action;
        }

        EndTurn(action);
        MarkPrompt();
        return action;
    }

    /// <summary>Runs the enemy turn Z)tats postponed until its screens were dismissed; a no-op otherwise.</summary>
    public void ResumeAfterZtats()
    {
        if (_turnPending)
        {
            _turnPending = false;

            // 21f9 redraws the arena (DS:204e, set by 21d4) before 19c8 and the enemy turn.
            RedrawArena();
            EndTurn(MondainAction.Ztats);
            MarkPrompt();
        }
    }

    private void EndTurn(MondainAction action)
    {
        bool wonByGet = action == MondainAction.GemDestroyed && Form == MondainForm.Collapsed;
        TrySpawnHazard();
        // 19c8 updates form before the victory check, then 186f precedes the loss check.
        var previous = Form;
        Form = BossHealth switch
        {
            <= 0 => MondainForm.Collapsed,
            <= RecoverThreshold => MondainForm.Fleeing,
            _ => MondainForm.Standing
        };
        if (Form != previous && Form != MondainForm.Standing)
        {
            // 19c8 restarts the frame cycle when the body changes to fleeing or collapsed (DS:0242 = 0).
            _bossFrame = 0;
        }

        if (Form == MondainForm.Collapsed && previous != MondainForm.Collapsed)
        {
            Print(MondainText.MondainDead);
            Line(GemDestroyed ? MondainText.Empty : MondainText.OrIsHe);
        }

        if (wonByGet || (GemDestroyed && Form == MondainForm.Collapsed))
        {
            Outcome = new MondainOutcome.Victory();
            Ending = new MondainEnding();

            // 1ea8 forces the sound flag on (DS:2090) and plays sound 5 three times under the victory box.
            Write(SoundFlagOffset, 1);
            for (int tone = 0; tone < 3; tone++)
            {
                Play(5);
            }

            return;
        }

        Respond();
        if (Health <= 0 || Food <= 0)
        {
            Write(HealthOffset, 0);
            Write(FoodOffset, 0);
            // 138d enters 12ec, which prints the first death line before drawing the box.
            Line(MondainText.ThouArtDead);
            Outcome = new MondainOutcome.Defeat(_departure with { Record = new PlayerRecord(_record) });
        }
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
