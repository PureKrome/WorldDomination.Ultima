using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Interiors;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>Runs OUT commands against the active player, with transient interior state kept out of the record.</summary>
public sealed partial class OutSession
{
    // OUT 1000:c3ca, c2ec and c31c; docs/ultima1/exe/OUT.EXE.md.
    private const int ViewColumns = 19, ViewRows = 9;
    private const int CenterColumn = ViewColumns / 2, CenterRow = ViewRows / 2;
    private const int LongitudeSeamShift = 77;
    private const int PassPolls = 1500, NoKeyWait = 3;
    private const int DeathPause = 80, RecoverySteps = 99, DeathDuration = DeathPause + 2 * RecoverySteps;
    /// <summary>Width of the OUT view in pixels, excluding the border.</summary>
    public const int ViewWidth = ViewColumns * OutTileSet.Size;
    /// <summary>Height of the OUT view in pixels, excluding the border.</summary>
    public const int ViewHeight = ViewRows * OutTileSet.Size;
    private readonly OutMap _map;
    private readonly OutTileSet _tiles;
    private readonly OutHandoff _handoff;
    private readonly PlayerSlotStorage? _storage;
    private readonly Func<string, int, byte[]> _readAsset;
    private readonly TimeProvider _clock;
    private OutShops _shops;
    private OutDialogue _dialogue;
    private DungeonRun? _dungeon;
    private InteriorVisit? _interior;
    private byte[]? _interiorLayouts;
    private TownTileSet? _townTiles;
    private SlotReplacementSnapshot? _occupant;
    private readonly SlotSidecar _sidecar;
    private OutRecord _record;
    private OutSurvival _survival;
    private readonly byte[] _pollTiles = new byte[ViewColumns * ViewRows];
    private bool _showPollTiles;
    private int _waterPhase;
    private int _polls;
    private int _pollTicks;
    private int _deathTicks;
    private readonly List<int> _sounds = [];
    private const int BlockedSound = 0, CommandSound = 1, DeathSound = 2, StepSound = 4, ResurrectedSound = 5;
    private readonly List<string> _turnMessages = [];
    private OutLineWriter? _writer;
    private int _delayTicks;

    // The message cursor of the current command over its turn messages (a043, ac0a, 9fd6).
    private OutLineWriter Writer => _writer ??= new(_turnMessages);

    internal event Action<int>? DungeonMonsterKilled;
    internal DungeonRun? ActiveDungeon => _dungeon;

    /// <summary>
    /// Gets or sets whether turning in a dungeon is free (the <c>freeTurning</c> option, an opt-in gameplay change under U1-12): when set, turning left,
    /// right or around still counts as a turn and redraws the view, but the monsters neither move nor attack after it. Off (the DOS rule) by default.
    /// </summary>
    public bool FreeTurning { get; set; }

    /// <summary>
    /// Gets or sets whether a dungeon level keeps the player's changes while the player climbs between levels (the <c>keepLevelChanges</c> option,
    /// #187, an opt-in gameplay change under U1-12): destroyed force fields and found secret doors stay for the rest of the visit, and leaving the
    /// dungeon or dying drops them, as every new visit generates level 1 again. Off (the DOS rule: every level change generates the level again) by default.
    /// </summary>
    public bool KeepLevelChanges { get; set; }
    internal InteriorVisit? ActiveInterior => _interior;

    /// <summary>The active OUT zone.</summary>
    public OutZone Zone => _interior?.Zone ?? (_dungeon is null ? OutZone.Overworld : OutZone.Dungeon);
    /// <summary>Overworld coordinates, unchanged while inside any location.</summary>
    public (int X, int Y) Position => _record.Position;
    /// <summary>Local coordinates in a town or castle.</summary>
    public (int X, int Y)? InteriorPosition => _interior?.Position;
    /// <summary>Current dungeon floor, if underground.</summary>
    public int? DungeonFloor => _dungeon?.Level;
    /// <summary>Current dungeon cell, if underground.</summary>
    public (int X, int Y)? DungeonPosition => _dungeon?.Position;
    /// <summary>Current compass direction, if underground.</summary>
    public OutDirection? DungeonFacing => _dungeon?.Facing;
    /// <summary>Combat and reward messages from the last dispatched overworld or dungeon turn.</summary>
    public IReadOnlyList<string> TurnMessages { get; }
    /// <summary>The command-line text DOS prints after an overworld step: the direction, or the blocked message (048a, 04af).</summary>
    public string? MoveText { get; private set; }
    /// <summary>Current OUT turn count, including the previously saved turns.</summary>
    public uint Turns { get; private set; }
    /// <summary>
    /// The status panel values (hit points, food, experience, coins) as DOS has drawn them. During an attack animation the
    /// redraws (bc8f, bd65, bdb0) come at fixed points, not when the record changes.
    /// </summary>
    public IReadOnlyList<int> StatusValues => _animation is { } frames ? frames[_frame].Status.ToArray() : [HitPoints, Food, Experience, Coins];

    /// <summary>Displayed hit points.</summary>
    public int HitPoints => _record.HitPoints;
    /// <summary>Displayed food.</summary>
    public int Food => _record.Food;
    /// <summary>Displayed experience.</summary>
    public int Experience => _record.Experience;
    /// <summary>Displayed coin count.</summary>
    public int Coins => _record.Coins;
    /// <summary>True when the player record's sound flag (offset 0x38, toggled by N) is on.</summary>
    public bool SoundEnabled => _record.SoundEnabled;

    /// <summary>Whether OUT is in its non-interactive death sequence. The view is blank throughout.</summary>
    public bool IsDead { get; private set; }
    /// <summary>Whether the current attack command is waiting for a direction.</summary>
    public bool IsAiming { get; private set; }

    private bool _firing;
    /// <summary>Whether a command is waiting for a reply.</summary>
    public bool IsInteracting => _dialogue.Active;
    /// <summary>The current prompt, or the last completed interaction's message.</summary>
    public string InteractionText => IsInteracting ? _dialogue.Prompt : _dialogue.Message;
    /// <summary>Menu or statistics rows for the active prompt.</summary>
    public IReadOnlyList<string> InteractionLines => _dialogue.Lines;
    /// <summary>Placed text for the Z)tats page or Ready menu, which replaces the view; empty otherwise.</summary>
    public IReadOnlyList<OutTextCell> InteractionCells => IsInteracting ? _dialogue.Cells : [];
    /// <summary>Whether the active box clears only its DOS window (5e4f) and leaves the view behind visible.</summary>
    public bool InteractionClearsWindow => IsInteracting && _dialogue.ClearsWindow;
    /// <summary>Whether the active box is a framed king or landmark screen (21c2): its own clear and frame.</summary>
    public bool InteractionFramesBox => IsInteracting && _dialogue.FramesBox;
    /// <summary>Whether the dungeon level and facing labels are hidden: ad9d and ad4d clear them for Z)tats, Ready and death.</summary>
    public bool HidesDungeonLabels => IsDead || InteractionCells.Count > 0;
    /// <summary>The 10c2 command line for an attack the readied weapon cannot make: DS:0228, its short name (DS:2804) and DS:0235.</summary>
    public string AttackRefusal => AttackWords() + OutText.Query;

    /// <summary>The quest rewards given to this character, recorded for the slot sidecar (U1-15) whatever the quest log setting.</summary>
    public IReadOnlyList<QuestHistoryEntry> QuestHistory => _sidecar.QuestHistory;

    /// <summary>The SPACE departure, if OUT is suspended at the shuttle handoff.</summary>
    public OutSpaceDeparture? PendingSpaceDeparture { get; private set; }

    private OutSession(
        OutHandoff handoff,
        OutRecord record,
        OutMap map,
        OutTileSet tiles,
        Func<string, int, byte[]> readAsset,
        TimeProvider? clock,
        PlayerSlotStorage? storage,
        SlotReplacementSnapshot? occupant,
        SlotSidecar? sidecar)
    {
        TurnMessages = _turnMessages.AsReadOnly();
        _handoff = handoff;
        _record = record;
        _map = map;
        _tiles = tiles;
        _shops = new(record);
        _dialogue = new(record, _shops, _turnMessages, Play);
        _readAsset = readAsset;
        _clock = clock ?? TimeProvider.System;
        _storage = storage;
        _occupant = occupant;
        _sidecar = sidecar ?? SlotSidecar.Create(SlotIdentity.From(record.Snapshot(record.Turns)));
        _survival = new(record, map, tiles, _clock.GetLocalNow(), ShownTiles);
        Turns = record.Turns;
        PrepareRecord();
    }

    // GEN 1000:1643 -> OUT 1000:03e9/8dae: re-read only the selected record, not inuse.u1.
    /// <summary>Loads an exact selected record (the reader must not trim saves) and read-only game assets.</summary>
    public static OutSession Start(
        OutHandoff handoff,
        Func<string, int, byte[]> readFile,
        TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        string playerFile = SaveSlot.FileName(handoff.Slot);
        byte[] bytes = readFile(playerFile, PlayerRecord.Size);
        if (bytes.Length != PlayerRecord.Size)
        {
            throw new InvalidDataException($"{playerFile}: Invalid save size.");
        }

        var record = new OutRecord(new PlayerRecord(bytes), playerFile);
        return StartOverworld(
            handoff,
            record,
            readFile,
            clock);
    }

    /// <summary>Loads the selected active save separately from read-only game assets.</summary>
    public static OutSession Start(
        OutHandoff handoff,
        PlayerSlotStorage storage,
        Func<string, int, byte[]> readAsset,
        TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(readAsset);
        var slot = storage.ReadForUpdate(handoff.Slot, out var record, out var occupant);
        string playerFile = SaveSlot.FileName(handoff.Slot);
        if (record is null)
        {
            throw new IOException($"{playerFile}: {slot.Problem ?? "Save slot no longer exists"}.");
        }

        return StartOverworld(
            handoff,
            new OutRecord(record, playerFile),
            readAsset,
            clock,
            storage,
            occupant,
            storage.ReadSidecar(handoff.Slot, record));
    }

    private static OutSession StartOverworld(
        OutHandoff handoff,
        OutRecord record,
        Func<string, int, byte[]> readAsset,
        TimeProvider? clock,
        PlayerSlotStorage? storage = null,
        SlotReplacementSnapshot? occupant = null,
        SlotSidecar? sidecar = null)
    {
        string tileFile = OutTileSet.FileName(handoff.Adapter);
        var tiles = new OutTileSet(handoff.Adapter, readAsset(tileFile, OutTileSet.FileSize(handoff.Adapter)));
        var map = new OutMap(readAsset(OutMap.FileName, OutMap.FileSize));
        return new(
            handoff,
            record,
            map,
            tiles,
            readAsset,
            clock,
            storage,
            occupant,
            sidecar);
    }

    /// <summary>Snapshots live state for a module handoff, without writing any file or taking a turn.</summary>
    public OutTransfer CaptureTransfer() => new(_handoff, _record.Snapshot(Turns));

    /// <summary>Re-enters the supported overworld from a returned record, retaining the loaded slot's save identity.</summary>
    public void ResumeFromTransfer(OutTransfer transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(transfer.Record);
        if (transfer.Handoff != _handoff)
        {
            throw new ArgumentException("The transfer must return to the original adapter and slot.", nameof(transfer));
        }

        _record = new OutRecord(transfer.Record, "OUT transfer");
        _shops = new(_record);
        _dialogue = new(_record, _shops, _turnMessages, Play);
        _survival = new(
            _record,
            _map,
            _tiles,
            _clock.GetLocalNow(),
            ShownTiles);
        _animation = null;
        _delayTicks = 0;
        _dungeon = null;
        ClearTurn();
        _open = _inherit = default;
        _area.Clear();
        CommandLine = string.Empty;
        _interior = null;
        Turns = _record.Turns;
        _waterPhase = 0;
        _showPollTiles = false;
        _polls = 0;
        _pollTicks = 0;
        IsDead = false;
        IsAiming = false;
        _firing = false;
        _castSpell = -1;
        PendingSpaceDeparture = null;
        PendingMondainDeparture = null;
        PrepareRecord();
    }

    private void PrepareRecord()
    {
        // Startup checks for death at 8e8f, then draws the status words at 8ea5.
        CheckDeath();
        _record.ClampStatus();
    }

    private bool CanDispatch => !IsDead && !IsAiming && !IsInteracting && !IsDeparting && !IsAnimating;

    /// <summary>Dispatches B, X, R, Z, T, S, G, H, V and outside a dungeon I, K, O, U, or supplies a DOS key byte to a prompt.</summary>
    public bool Interact(char key)
    {
        if (IsInteracting)
        {
            if (IsAnimating)
            {
                return false; // ac2b has not returned yet: the key waits in the BIOS buffer.
            }

            if (_dialogue.Reply(key))
            {
                CommandLine = _dialogue.Message;
                AfterCommand();
            }

            return true;
        }

        char command = char.ToUpperInvariant(key);
        if (!CanDispatch || !DispatchesInteraction(command))
        {
            return false;
        }

        BeforeKeyCommand();
        _dialogue.Start(command, () => command switch
        {
            'B' => Board(),
            'X' => Disembark(),
            'T' => Transact(),
            'S' => Steal(),
            'G' => Get(),
            'U' => Unlock(),
            'D' => Drop(),
            'I' => Inform(),
            'K' => Refuse(OutText.KLimb + OutText.Query), // 581a: DS:0cdc, DS:0235 and sound 1 outside a dungeon.
            'O' => Refuse(OutText.OpenWord + OutText.Query), // 59d7: DS:0d13, DS:0235 and sound 1 outside a dungeon.
            'H' => Refuse(OutText.HyperJump), // 559a: DS:0c2f and sound 1.
            'V' => Refuse(OutText.ViewQuery), // 7b4c: DS:1637 and sound 1.
            _ => throw new InvalidOperationException("Not an immediate interaction.")
        });
        if (command == 'Z')
        {
            CommandLine = OutStatsPage.Title; // bfe6 ends the command line with ac0a before drawing; ab39 prompts under it.
        }

        if (!IsInteracting)
        {
            // ac0a/add3 end the command line at a departure too (118d, 126a); the exec leaves it on screen.
            CommandLine = _dialogue.Message;
            if (!IsDeparting)
            {
                AfterCommand();
            }
        }

        return true;
    }

    private string? Board()
    {
        if (Zone != OutZone.Overworld || _record.Vehicle != OutVehicle.Foot)
        {
            // 118d: DS:023a or DS:0241, then sound 1.
            return Refuse((Zone != OutZone.Overworld ? OutText.BoardQuery : OutText.ExitCraftFirst));
        }

        byte tile = _survival.TileAt(Position, firstObject: 1);
        var vehicle = tile switch
        {
            >= 11 and <= 14 => (OutVehicle)(tile - 10),
            15 or 16 => (OutVehicle)(tile - 11),
            17 => OutVehicle.Shuttle,
            TimeMachineTile => OutVehicle.TimeMachine,
            _ => OutVehicle.Foot
        };
        if (vehicle == OutVehicle.Foot)
        {
            return Refuse(OutText.NothingToBoard); // 118d: DS:0257 and sound 1.
        }

        _record.Board(tile, vehicle);
        // 118d: DS:0269 for tiles 11 and 12 (horse and cart), otherwise DS:0270, then the DS:29ae name.
        string line = (tile is 11 or 12 ? OutText.Mount : OutText.BoardWord)
            + OutItemNames.Get(OutItemKind.Vehicle, (int)vehicle);
        if (vehicle == OutVehicle.Shuttle)
        {
            // 126a enters 1135 before returning to the OUT loop at 9054.
            PendingSpaceDeparture = new(CaptureTransfer());
            _showPollTiles = false;
            return line;
        }

        return vehicle == OutVehicle.TimeMachine ? BoardTimeMachine(line) : line;
    }

    private string Disembark()
    {
        // 7d6b: DS:16ab outside the overworld, DS:16b1 on foot, DS:0172 when parking fails, each with sound 1.
        // Every vehicle, including the shuttle, takes the same path.
        if (Zone != OutZone.Overworld)
        {
            return Refuse(OutText.XitQuery);
        }

        if (_record.Vehicle == OutVehicle.Foot)
        {
            return Refuse(OutText.XitWhat);
        }

        if (TileForTransport(Position) > OutMap.Woods ||
            !Neighborhood(2).Any(point => RawMapTile(point) != OutMap.Water))
        {
            return Refuse(OutText.CannotLeave);
        }

        // 7e21 reads DS:8b31 (8adc + 9*9 + 4), populated by the object-inclusive redraw.
        _record.Disembark(ViewTile(CenterColumn, CenterRow));
        return OutText.XitWord;
    }

    private string Steal()
    {
        if (_interior is null)
        {
            // 5db1 outside a town or castle: DS:0235 after "Steal", with sound 1.
            Play(1);
            return OutText.StealWord + OutText.Query;
        }

        return _interior.Steal(
            _record,
            _survival.Random,
            _turnMessages,
            Play);
    }

    private string? Transact()
    {
        if (_interior is { Zone: OutZone.Castle } castle)
        {
            return TransactKing(castle);
        }

        if (_interior is not { Zone: OutZone.Town } visit)
        {
            return Refuse(OutText.TransactQuery); // 7b17: DS:162d and sound 1 outside a town or castle.
        }

        if (visit.Alerted)
        {
            _turnMessages.Add(OutText.NoTalk); // 7377 checks [ad46] before the counter: DS:1272, no sound.
            return OutText.TransactWord;
        }

        if (visit.CounterTile is < OutShops.FirstCounter or > OutShops.LastCounter)
        {
            _turnMessages.Add(OutText.NotByCounter); // 7377: DS:128a on its own line, then sound 1.
            Play(CommandSound);
            return OutText.TransactWord;
        }

        _dialogue.Transact(
            visit,
            Turns,
            index => BuyTransport(visit, index),
            selling => new OutTavern(_record, _survival.Random, _dialogue).Transact(visit, selling));
        return null;
    }

    private OutTransportSale BuyTransport(InteriorVisit visit, int index)
    {
        if (_record.Coins < _shops.TransportPrice(index))
        {
            return new(OutPurchase.NoMoney);
        }

        byte terrain = OutShops.TransportTerrain(visit, index);
        foreach (var point in Neighborhood(1))
        {
            if (TileForTransport(point) == terrain)
            {
                if (!OutMap.Contains(point))
                {
                    return new(OutPurchase.Nothing, "Off-map placement unsupported.");
                }

                _shops.ChargeForTransport(index);
                return new(
                    OutPurchase.Bought,
                    Complete: () => _shops.DeliverTransport(
                        visit,
                        index,
                        point,
                        terrain));
            }
        }

        return new(OutPurchase.Nothing, "No supported parking tile.");
    }

    // 6fa3 searches rows first; 52ab and 7d6b only use the counts or presence.
    private IEnumerable<(int X, int Y)> Neighborhood(int radius)
    {
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                yield return (Position.X + x, Position.Y + y);
            }
        }
    }

    private byte RawMapTile((int X, int Y) point) => OutMap.Contains(point) ? _map.TileAt(point)
        : _map.ProjectileTerrain(
            point,
            _record,
            _tiles,
            _waterPhase);

    private byte TileForTransport((int X, int Y) point)
    {
        int index = _record.FindObject(point, first: 1);
        return index < 0 ? RawMapTile(point) : _record.Objects[index].Tile;
    }

    /// <summary>
    /// Gets a value indicating whether the character was edited (<see cref="EditCharacter"/>) since it was loaded or last saved. The edit is only
    /// in memory until the next <see cref="Save"/> (OUT <c>Q</c>, U1-18).
    /// </summary>
    public bool HasUnsavedCharacterEdits { get; private set; }

    /// <summary>Gets a value indicating whether the character can be edited now: the game is not in a prompt, an animation, the death sequence or a departure.</summary>
    public bool CanEditCharacter => CanDispatch;

    /// <summary>Gets the loaded character's name, which an edit never changes.</summary>
    public string CharacterName => _record.Name;

    /// <summary>Reads a field of the running character.</summary>
    /// <param name="field">The field.</param>
    /// <returns>Its current value.</returns>
    public int CharacterValue(CharacterField field) => _record.Read(field);

    /// <summary>
    /// Applies a character edit (U1-18) to the running session, in memory only: the write to the slot happens on the next <see cref="Save"/>. The
    /// same <see cref="CharacterEditor"/> the launcher uses checks and applies it, so both produce the same bytes. Game rules are untouched.
    /// </summary>
    /// <param name="edit">The edit.</param>
    /// <returns>Applied, Rejected (nothing changed) or Failed when the game is busy.</returns>
    public CharacterEditResult EditCharacter(CharacterEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        if (!CanEditCharacter)
        {
            return new CharacterEditResult.Failed("Finish what the game is doing first.");
        }

        var result = _record.Edit(edit);
        if (result is CharacterEditResult.Applied && !edit.IsEmpty)
        {
            HasUnsavedCharacterEdits = true;
        }

        return result;
    }

    /// <summary>Runs Q: saves the pre-command record and keeps playing. Returns an error message, or null on success.</summary>
    public string? Save()
    {
        if (!CanDispatch)
        {
            if (IsDeparting)
            {
                return PendingSpaceDeparture is not null
                    ? "OUT is suspended at the SPACE handoff."
                    : "OUT is suspended at the MONDAIN handoff.";
            }

            return IsDead ? "The death sequence is still in progress."
                : IsAiming ? "Choose an attack direction first." : "Finish the current prompt first.";
        }

        BeforeKeyCommand();
        string? problem;
        try
        {
            if (Zone != OutZone.Overworld) // OUT 1000:5b54, DS:8b9a must be zero.
            {
                Play(CommandSound); // 5b54: DS:0d44, DS:0d4c then sound 1.
                CommandLine = OutText.QuitWord + OutText.OutdoorsOnly;
                problem = CommandLine;
            }
            else if (_storage is null || _occupant is null)
            {
                problem = "Save writing is not available.";
            }
            else
            {
                _occupant = _storage.UpdateSlot(_record.Snapshot(Turns), _occupant, _sidecar);
                HasUnsavedCharacterEdits = false;
                CommandLine = OutText.QuitWord + OutText.SavingGame + OutText.Saved;
                problem = null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = ex.Message;
        }
        AfterCommand();
        return problem;
    }

    /// <summary>Runs an arrow command, including the turn increment even if movement is blocked.</summary>
    public OutMoveResult Move(OutDirection direction)
    {
        if (!CanDispatch)
        {
            return OutMoveResult.Unavailable;
        }

        if (_dungeon is not null)
        {
            throw new InvalidOperationException("Use dungeon commands underground.");
        }

        var (dx, dy) = DirectionDelta(direction);
        MoveText = null;
        BeforeKeyCommand();
        if (_interior is { } interior)
        {
            var step = interior.Move(dx, dy);
            CommandLine = step switch
            {
                OutMoveResult.Moved => OutItemNames.DirectionName((int)direction),
                OutMoveResult.InteriorBlocked => OutText.InteriorBlocked,
                _ => ""
            };
            if (step == OutMoveResult.ExitedInterior)
            {
                if (interior.Zone == OutZone.Castle && interior.PrincessAdjacent())
                {
                    RescuePrincess(interior);
                    return step;
                }

                // 2ead changes the zone, not the overworld coordinates in the record.
                _interior = null;
            }
            else
            {
                // 2e22: a step plays sound 4 for any vehicle; a blocked step plays sound 1.
                Play(step == OutMoveResult.Moved ? StepSound : CommandSound);
            }

            AfterCommand();
            return step;
        }

        int x = Position.X + dx;
        var target = OutMap.Wrap(x, Position.Y + dy);
        byte targetTile = _survival.TileAt(target, firstObject: 1);
        var result = CheckMovement(targetTile, _record.Vehicle);
        MoveText = BlockedText(result, targetTile, out string? nameLine) ?? OutItemNames.DirectionName((int)direction);
        if (nameLine is not null)
        {
            _turnMessages.Add(nameLine); // 04af tile 0x2f: add3 and 9fd6(1,0x18) start a new line before the name.
        }

        CommandLine = MoveText;
        if (result == OutMoveResult.Moved)
        {
            // 04af checks a normally wrapped neighbor, but b79a/b852 additionally shift Y when
            // committing an X-edge move. Do not use that shifted Y for the collision check.
            if (x is < 0 or >= OutMap.Width)
            {
                target.Y = Position.Y < LongitudeSeamShift ? Position.Y + LongitudeSeamShift : Position.Y - LongitudeSeamShift;
            }

            int previous = OutMap.Continent(Position);
            _record.MovePlayer(target);
            if (OutMap.Continent(target) != previous)
            {
                _survival.Despawn(previous);
            }

            // cmd_move (066f) plays sound 4 for foot, horse and cart only.
            if (_record.Vehicle < OutVehicle.Raft)
            {
                Play(StepSound);
            }
        }
        else
        {
            // can_move_overworld (04af) and its blocked_message helper (048a) play sound 0.
            Play(BlockedSound);
        }

        AfterCommand();
        return result;
    }

    internal static (int X, int Y) DirectionDelta(OutDirection direction) => direction switch
    {
        OutDirection.West => (-1, 0),
        OutDirection.East => (1, 0),
        OutDirection.North => (0, -1),
        OutDirection.South => (0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    /// <summary>Runs E)nter using OUT's coordinate table, not the terrain tile.</summary>
    public OutEnterResult Enter() => EnterLocation(dungeonsOnly: false);

    /// <summary>Runs E)nter through the dungeon-only interface.</summary>
    public DungeonEnterResult EnterDungeon()
    {
        return EnterLocation(dungeonsOnly: true) switch
        {
            OutEnterResult.Entered entered => new DungeonEnterResult.Entered(entered.Name),
            OutEnterResult.OtherLocation => new DungeonEnterResult.OtherLocation(),
            OutEnterResult.Unavailable unavailable => new DungeonEnterResult.Unavailable(unavailable.Problem),
            _ => new DungeonEnterResult.NothingToEnter()
        };
    }

    private OutEnterResult EnterLocation(bool dungeonsOnly)
    {
        if (!CanDispatch)
        {
            return new OutEnterResult.Unavailable("OUT is not accepting commands.");
        }

        BeforeKeyCommand();
        OutEnterResult result;
        try
        {
            result = Zone == OutZone.Overworld ? TryEnterLocation(dungeonsOnly) : new OutEnterResult.NothingToEnter();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            result = new OutEnterResult.Unavailable(ex.Message);
        }

        // 52ab: DS:0bb0 + DS:0bb6 ("Entering...") ends the command line; the name follows on the next line, with
        // DS:0bbd ("The city of ") only for towns. Nothing to enter prints DS:0235 and sound 1.
        CommandLine = OutText.EnterWord;
        switch (result)
        {
            case OutEnterResult.Entered entered:
                CommandLine += OutText.EnteringSuffix;
                _turnMessages.Add(entered.Zone == OutZone.Town ? OutText.TheCityOf + entered.Name : entered.Name);
                break;
            case OutEnterResult.Landmark landmark:
                CommandLine += OutText.EnteringSuffix;
                _turnMessages.Add(landmark.Name);
                if (_questCompleted)
                {
                    _turnMessages.Add(OutText.CompletedQuest); // 5085, after the name and before the gain text.
                    _questCompleted = false;
                }

                break;
            case OutEnterResult.NothingToEnter:
                CommandLine += OutText.Query;
                Play(CommandSound);
                break;
        }

        if (!IsInteracting)
        {
            AfterCommand(enteringInterior: result is OutEnterResult.Entered { Zone: OutZone.Castle or OutZone.Town });
        }

        return result;
    }

    private OutEnterResult TryEnterLocation(bool dungeonsOnly)
    {
        int location = OutData.LocationAt(Position);
        if (location == 0)
        {
            return new OutEnterResult.NothingToEnter();
        }

        if (location >= OutData.FirstDungeon)
        {
            return TryEnterDungeon(location);
        }

        if (dungeonsOnly)
        {
            return new OutEnterResult.OtherLocation();
        }

        return location >= OutData.FirstLandmark
            ? VisitLandmark(location)
            : TryEnterInterior(location);
    }

    private OutEnterResult TryEnterDungeon(int location)
    {
        string name = OutData.LocationNames[location];
        _dungeon = new(
            Position,
            _record.Seed,
            _clock,
            _survival.Random);
        _dungeon.MonsterKilled += OnDungeonMonsterKilled;
        _dungeon.Sound = Play;
        return new OutEnterResult.Entered(OutZone.Dungeon, name);
    }

    private OutEnterResult TryEnterInterior(int location)
    {
        string name = OutData.LocationNames[location];
        var layouts = _interiorLayouts ?? _readAsset(InteriorVisit.LayoutFileName, InteriorVisit.LayoutFileSize);
        if (layouts.Length < InteriorVisit.LayoutFileSize)
        {
            return new OutEnterResult.Unavailable($"{InteriorVisit.LayoutFileName}: expected at least {InteriorVisit.LayoutFileSize} bytes.");
        }

        if (_townTiles is null)
        {
            var adapter = _handoff.Adapter;
            string fileName = TownTileSet.FileName(adapter);
            int size = TownTileSet.FileSize(adapter);
            byte[] bytes = _readAsset(fileName, size);
            if (bytes.Length < size)
            {
                return new OutEnterResult.Unavailable($"{fileName}: expected at least {size} bytes.");
            }

            _townTiles = new TownTileSet(adapter, bytes.AsSpan(0, size).ToArray());
        }

        var visit = InteriorVisit.Create(
            layouts,
            location,
            name);

        _interiorLayouts ??= layouts.AsSpan(0, InteriorVisit.LayoutFileSize).ToArray();
        _interior = visit;
        if (visit.Zone == OutZone.Town)
        {
            foreach (var point in Neighborhood(1))
            {
                byte tile = TileForTransport(point);
                if (tile <= OutMap.Woods)
                {
                    visit.TransportTerrain[tile]++;
                }
            }
        }

        if (visit.Zone == OutZone.Castle)
        {
            visit.RollKeyFit(_survival.Random);
        }

        // 2a73 suppresses NPC actions on the entry turn (previous zone differs).
        return new OutEnterResult.Entered(visit.Zone, name);
    }

    /// <summary>Runs a dungeon command, taking a turn for each completed attempt.</summary>
    public DungeonCommandResult NavigateDungeon(DungeonCommand command)
    {
        if (_dungeon is not { } dungeon || !CanDispatch)
        {
            return DungeonCommandResult.NotInDungeon;
        }

        BeforeKeyCommand();
        int spell = _record.Inventory.Readied(OutItemKind.Spell);
        var (dx, dy) = DungeonRun.Delta(dungeon.Facing);
        var result = command switch
        {
            DungeonCommand.Forward => dungeon.Forward() ? DungeonCommandResult.Moved : DungeonCommandResult.Blocked,
            DungeonCommand.TurnLeft => Turn(dungeon, (dy, -dx)),
            DungeonCommand.TurnRight => Turn(dungeon, (-dy, dx)),
            DungeonCommand.TurnAround => Turn(dungeon, (-dx, -dy)),
            DungeonCommand.Search => SearchDungeon(dungeon),
            DungeonCommand.Climb => dungeon.Climb(KeepLevelChanges),
            DungeonCommand.Pass => DungeonCommandResult.Passed,
            DungeonCommand.Attack => dungeon.Attack(
                _record,
                _survival.ReadiedWeaponRange(),
                _turnMessages),
            DungeonCommand.Open => dungeon.Open(_record, _turnMessages),
            DungeonCommand.Unlock => dungeon.Unlock(_record, _turnMessages),
            DungeonCommand.Cast => dungeon.Cast(_record, _turnMessages),
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
        if (result == DungeonCommandResult.Blocked)
        {
            Play(BlockedSound); // move_forward (4b16).
        }

        CommandLine = DungeonLine(command, result, spell);

        if (result == DungeonCommandResult.CannotAttack)
        {
            Play(CommandSound); // 10c2: DS:0235 and sound 1 when the readied weapon has no range.
        }

        if (result is DungeonCommandResult.NoLadder or DungeonCommandResult.FaceLadder)
        {
            Play(CommandSound); // 581a refusals: DS:0ce3, or DS:0cea, then sound 1.

            if (result == DungeonCommandResult.FaceLadder)
            {
                _turnMessages.Add(OutText.FaceLadder); // DS:0cea follows "K-Limb" on its own line.
            }
        }

        if (result == DungeonCommandResult.Exited)
        {
            dungeon.AwardExitBonus(_record, _turnMessages);
            _dungeon = null;
            ForgetFoundSecretDoors();
        }

        if (result != DungeonCommandResult.StalledRoll)
        {
            AfterCommand(monstersWait: FreeTurning && result == DungeonCommandResult.Turned);
        }

        return result;
    }

    private static DungeonCommandResult Turn(DungeonRun dungeon, (int X, int Y) direction)
    {
        dungeon.Turn(direction);
        return DungeonCommandResult.Turned;
    }

    private void AfterCommand(bool enteringInterior = false, bool monstersWait = false)
    {
        // 9054–9075: check the zone after the command, not before it.
        _showPollTiles = false;
        _polls = 0;
        _pollTicks = 0;
        bool outside = Zone == OutZone.Overworld;
        if (outside)
        {
            AnimateWater();
            _survival.CheckSpawn();
        }

        Turns = unchecked(Turns + 1);
        if (outside)
        {
            _survival.Act(_waterPhase, Writer, Play);
            _survival.ConsumeFood();
        }
        else
        {
            // 0761 prints nothing for a gain capped to 0, so the prefix its caller printed stays open and the next text continues it.
            var dangling = _dungeon?.TakeOpenRow() ?? default;
            int firstNew = _turnMessages.Count;
            // The free turning option (U1-12, off by default) skips the monsters' moves and attacks after a turn; DOS always runs them.
            if (!monstersWait)
            {
                _dungeon?.Act(_record, _turnMessages);
            }

            if (_dungeon is { } active)
            {
                // 9054: draw_dungeon_view runs after the monsters; 3ba5, 3bf5 and 3c13 print the visible
                // monster, coffin and chest names to the message area as they draw.
                var labels = new List<string>();
                new DungeonView(new byte[ViewWidth * ViewHeight], _handoff.Adapter, labels).Draw(active);
                _turnMessages.AddRange(labels);
                RecordDungeonView(active);
            }

            if (dangling.Text.Length > 0)
            {
                if (_turnMessages.Count > firstNew)
                {
                    _turnMessages[firstNew] = dangling.Overlay(_turnMessages[firstNew]);
                }
                else
                {
                    _open = dangling;
                }
            }

            // 8ceb runs 2a73 in towns and castles; it skips NPCs while [8b9c] still holds the old zone.
            if (!enteringInterior && _interior is { } visit)
            {
                visit.Act(
                    _record,
                    _survival.Random,
                    _turnMessages,
                    Play);
            }
        }

        if (_writer is { } writer && writer.Open.Text.Length > 0)
        {
            _open = writer.Open; // 0cf3 left the Killed the line open, and bd65 put the cursor back at column 1.
        }

        StartAnimation();
        CheckDeath();
    }

    /// <summary>Runs one Space command. Returns false if OUT is not accepting commands.</summary>
    public bool Pass()
    {
        if (!CanDispatch)
        {
            return false;
        }

        BeforeKeyCommand();
        CommandLine = OutText.PassWord;
        AfterCommand();
        return true;
    }

    /// <summary>Runs the DOS fallback for an unknown printable key byte, not a recognized but unported command.</summary>
    public bool UnknownKey(char key)
    {
        char upper = key is >= 'a' and <= 'z' ? char.ToUpperInvariant(key) : key;
        // CS:8f13. The four arrows are extended keys and do not enter this printable path.
        const string CommandKeys = " 2468ABCDEFGHIKNOQRSTUVXZ";
        if (!CanDispatch || key is < ' ' or > '\u00ff' or '\u007f' || CommandKeys.Contains(upper, StringComparison.Ordinal))
        {
            return false;
        }

        BeforeKeyCommand();
        Play(CommandSound); // cmd_unknown (1000:6883).
        CommandLine = OutText.Huh;
        AfterCommand();
        return true;
    }

    /// <summary>Runs N)oise (OUT 1000:58bd). Returns the new sound state, or null if OUT is not accepting commands.</summary>
    public bool? ToggleSound()
    {
        if (!CanDispatch)
        {
            return null;
        }

        BeforeKeyCommand();
        bool enabled = _record.ToggleSound();
        CommandLine = OutText.Noise + (enabled ? OutText.NoiseOn : OutText.NoiseOff); // 58bd.
        AfterCommand();
        return enabled;
    }

    /// <summary>Returns and clears the OUT sound routine ids requested since the last call.</summary>
    public IReadOnlyList<int> TakeSounds()
    {
        int[] sounds = [.. _sounds];
        _sounds.Clear();
        return sounds;
    }

    // play_sound (0476) does nothing when the sound flag is off.
    private void Play(int id)
    {
        if (_record.SoundEnabled)
        {
            _sounds.Add(id);
        }
    }

    /// <summary>Records one DOS poll with no key. Returns true if it completed a command.</summary>
    public bool PollWithoutKey()
    {
        if (IsDead || IsDeparting || IsAnimating)
        {
            return false;
        }

        if (IsInteracting)
        {
            if (!_dialogue.Poll())
            {
                return false;
            }

            AfterCommand();
            return true;
        }

        if (IsAiming)
        {
            if (++_polls < PassPolls)
            {
                return false;
            }

            _aimTimedOut = true;
            if (IsCasting)
            {
                _ = CompleteCast(null, timedOut: true);
                _aimTimedOut = false;
                return true;
            }

            // b9b9 returns zero, which passes 108c and draws damage in 0fef/1026.
            // 0cf3's direction-zero offsets are undefined: do not invent a ray or hit.
            _ = _firing ? _survival.RollVehicleDamage() : _survival.RollWeaponDamage();
            _ = FinishAttack(null);
            return true;
        }

        RecordMainPoll();
        if (_polls < PassPolls)
        {
            return false;
        }

        CommitMessages();
        ClearTurn();
        CommandLine = OutText.PassWord; // The idle timeout passes the turn like Space.
        AfterCommand();
        return true;
    }

    private void AnimateWater() => _waterPhase = (_waterPhase + 1) % OutTileSet.Size;

    private void BeforeKeyCommand()
    {
        CommitMessages();
        ClearTurn();
        _pollTicks = 0;
        RecordMainPoll();
    }

    private void RecordMainPoll()
    {
        // 8ec8–8edb: increment and animate on both empty and key-returning main polls.
        _polls++;
        if (Zone != OutZone.Overworld)
        {
            return;
        }

        AnimateWater();
        for (int column = 0; column < ViewColumns; column++)
        {
            for (int row = 0; row < ViewRows; row++)
            {
                _pollTiles[row * ViewColumns + column] = _survival.AnimateTile(ViewTile(column, row), _polls);
            }
        }

        _showPollTiles = true;
    }

    /// <summary>Starts A)ttack outdoors or in a castle, optionally with a direction shortcut.</summary>
    public OutAttackResult BeginAttack(OutDirection? direction = null)
    {
        if (!CanDispatch || Zone == OutZone.Dungeon)
        {
            return OutAttackResult.Unavailable;
        }

        BeforeKeyCommand();
        if (_survival.ReadiedWeaponRange() == 0)
        {
            Play(CommandSound); // 10c2: DS:0235 and sound 1 when the readied weapon has no range.
            CommandLine = AttackRefusal;
            AfterCommand();
            return OutAttackResult.CannotAttack;
        }

        _polls = 0;
        IsAiming = true;
        CommandLine = AttackWords() + OutText.ColonSpace; // 10c2 prints DS:0237 and waits for the direction.
        return direction is null ? OutAttackResult.AwaitingDirection : FinishAttack(direction);
    }

    /// <summary>Completes the pending attack. A null direction cancels it and spends its turn.</summary>
    public OutAttackResult FinishAttack(OutDirection? direction)
    {
        if (!IsAiming || IsCasting)
        {
            return OutAttackResult.Unavailable;
        }

        IsAiming = false;
        bool firing = _firing;
        _firing = false;
        // 1072 prints the direction name, DS:0220 for any other key, and nothing at the timeout (direction 0).
        CommandLine = (firing ? FirePrompt : AttackWords() + OutText.ColonSpace)
            + (direction is { } named ? OutItemNames.DirectionName((int)named) : _aimTimedOut ? "" : OutText.NoneLower);
        _aimTimedOut = false;
        var result = direction is >= OutDirection.West and <= OutDirection.South and var aim
            ? firing ? _survival.FireVehicle(aim, _waterPhase, Writer, Play) : AttackInZone(aim)
            : OutAttackResult.Cancelled;
        AfterCommand();
        return result;
    }

    /// <summary>Whether the pending direction prompt belongs to F)ire rather than A)ttack.</summary>
    public bool IsFiring => _firing;

    /// <summary>The command line while the direction is awaited:DS:0bd0 plus DS:0bdc or DS:0be6 for F)ire.</summary>
    public string FirePrompt => OutText.FireWord + (_record.Vehicle == OutVehicle.Frigate ? OutText.Cannons : OutText.Lasers);

    /// <summary>The refusal line of F)ire: DS:0bca ("Fire?") underground, in towns and castles, else DS:0bd0 + DS:0bd6.</summary>
    public string FireRefusal => Zone == OutZone.Overworld ? OutText.FireWord + OutText.FireWhat : OutText.FireQuery;

    /// <summary>Starts F)ire (cmd_fire, 53da): a frigate's cannons or an aircar's lasers, optionally with a direction.</summary>
    public OutAttackResult BeginFire(OutDirection? direction = null)
    {
        if (!CanDispatch)
        {
            return OutAttackResult.Unavailable;
        }

        BeforeKeyCommand();
        if (Zone != OutZone.Overworld || _record.Vehicle is not (OutVehicle.Frigate or OutVehicle.Aircar))
        {
            Play(CommandSound); // 53da: DS:0bca, or DS:0bd0 + DS:0bd6, then sound 1.
            CommandLine = FireRefusal;
            AfterCommand();
            return OutAttackResult.CannotAttack;
        }

        _polls = 0;
        IsAiming = true;
        _firing = true;
        CommandLine = FirePrompt;
        return direction is null ? OutAttackResult.AwaitingDirection : FinishAttack(direction);
    }

    private OutAttackResult AttackInZone(OutDirection aim)
    {
        // 0cf3 sends zones 1 (town) and 2 (castle) to 2b6d.
        if (_interior is not { } visit)
        {
            return _survival.AttackMonster(aim, _waterPhase, Writer, Play);
        }

        return _survival.RollWeaponDamage() is { } damage
            ? visit.Attack(
                aim,
                _survival.ReadiedWeaponRange(),
                damage,
                _record,
                _survival.Random,
                _turnMessages,
                Play)
            : OutAttackResult.Unavailable;
    }

    /// <summary>Advances one DOS INT 1Ch timer tick. Returns whether the host should redraw.</summary>
    public bool AdvanceDosTimerTick()
    {
        if (IsDeparting)
        {
            return false;
        }

        if (_delayTicks > 0)
        {
            return --_delayTicks == 0; // ac2b(5) in 4bd6 and ac2b(10) in 7738: nothing changes until the wait ends.
        }

        if (IsAnimating)
        {
            return AdvanceAnimation();
        }

        if (IsDead)
        {
            return AdvanceDeath();
        }

        if (++_pollTicks < NoKeyWait)
        {
            return false;
        }

        _pollTicks = 0;
        bool completed = PollWithoutKey();
        return completed || !IsAiming && !IsInteracting && Zone == OutZone.Overworld;
    }

    /// <summary>
    /// Whether an attack's projectile is still being drawn: 0cf3 and 81fc draw tile 0x32 (0x31 for a spell) with
    /// <c>a5b4</c> and wait on sounds and <c>ac2b(2)</c> between the steps, so DOS accepts no key until they end.
    /// </summary>
    public bool IsAnimating => _animation is not null || _delayTicks > 0;

    private IReadOnlyList<OutAnimationFrame>? _animation;
    private int _frame, _frameTicks;

    // The tiles on screen when an attack starts: the last poll's animated view, if it is showing.
    private byte[]? ShownTiles() => _showPollTiles ? _pollTiles : null;

    private void StartAnimation()
    {
        var frames = _survival.TakeFrames();
        if (frames.Count > 0)
        {
            _animation = frames;
            _frame = 0;
            _frameTicks = 0;
        }
    }

    private bool AdvanceAnimation()
    {
        if (++_frameTicks < _animation![_frame].Ticks)
        {
            return false;
        }

        _frameTicks = 0;
        if (++_frame >= _animation.Count)
        {
            _animation = null;
        }

        return true;
    }

    private bool AdvanceDeath()
    {
        if (_deathTicks >= DeathDuration)
        {
            return false;
        }

        int tick = ++_deathTicks;
        if (tick < DeathPause)
        {
            return false;
        }

        if (tick == DeathPause)
        {
            _turnMessages.Add(OutText.Resurrection); // c47c prints DS:3a0a after the 80-callback wait.
        }

        if (tick < DeathPause + RecoverySteps)
        {
            _record.SetVitals(HitPoints + 1, Food);
        }
        else if (tick < DeathDuration)
        {
            if (tick == DeathPause + RecoverySteps)
            {
                _survival.ClearMonsters();
            }

            _record.SetVitals(HitPoints, Food + 1);
        }
        else
        {
            Play(ResurrectedSound); // c47c plays sound 5 before 8c20 relocates the player.
            if (_survival.Resurrect())
            {
                IsDead = false;
            }
        }

        return true;
    }

    private void CheckDeath()
    {
        if (HitPoints > 0 && Food > 0)
        {
            return;
        }

        _survival.BeginDeath();
        _dungeon = null;
        ForgetFoundSecretDoors();
        _interior = null;
        _deathTicks = 0;
        IsDead = true;

        // c47c blanks the view (a074), plays sound 2 three times, then prints the name and DS:39fa.
        Play(DeathSound);
        Play(DeathSound);
        Play(DeathSound);
        _turnMessages.Add(_record.Name + OutText.ThouArtDead);
    }

    // 048a prints message n of the DS:37ae table; 04af's monster case prints "Blocked by a" (DS:378c), "n" before a
    // vowel (b900), a space, the 0742 name and DS:018d. For tile 0x2f add3 and 9fd6(1,0x18) end the line after the
    // space, so the name and DS:018d are a second line (nameLine).
    private string? BlockedText(OutMoveResult result, byte tile, out string? nameLine)
    {
        nameLine = null;
        int message = result switch
        {
            OutMoveResult.Water => 0,
            OutMoveResult.Mountains => 1,
            OutMoveResult.Woods => 2,
            OutMoveResult.FrigateNeedsWater => 3,
            OutMoveResult.RaftNeedsWater => 4,
            OutMoveResult.CannotMoveOnLand => 6,
            OutMoveResult.Monster => OutText.BlockedByMonster,
            _ => -1
        };
        if (message < 0)
        {
            return null;
        }

        string text = OutData.BlockedMessages[message];
        if (result != OutMoveResult.Monster)
        {
            return text;
        }

        string name = OutData.MonsterName(tile) ?? "";
        string first = text + (OutText.IsVowel(name) ? "n" : "") + " ";
        if (tile == OutSurvival.LastMonster)
        {
            nameLine = name + OutText.Exclaim;
            return first;
        }

        return first + name + OutText.Exclaim;
    }

    // OUT 1000:04af: preserve the order of the checks and the inclusive 19–47 range.
    private static OutMoveResult CheckMovement(byte tile, OutVehicle vehicle) => tile switch
    {
        >= OutSurvival.FirstMonster and <= OutSurvival.LastMonster => OutMoveResult.Monster,
        OutMap.Mountains => OutMoveResult.Mountains,
        OutMap.Water when vehicle is not (OutVehicle.Raft or OutVehicle.Frigate or OutVehicle.Aircar) => OutMoveResult.Water,
        OutMap.Water => OutMoveResult.Moved,
        OutMap.Woods when vehicle == OutVehicle.Aircar => OutMoveResult.Woods,
        _ when vehicle == OutVehicle.Frigate => OutMoveResult.FrigateNeedsWater,
        _ when vehicle == OutVehicle.Raft => OutMoveResult.RaftNeedsWater,
        _ when vehicle > OutVehicle.Aircar => OutMoveResult.CannotMoveOnLand,
        _ => OutMoveResult.Moved
    };

    /// <summary>Renders the active 304 × 144 view as row-major palette indices, without the host border.</summary>
    public void DrawView(Span<byte> pixels)
    {
        if (pixels.Length < ViewWidth * ViewHeight)
        {
            throw new ArgumentException("The buffer must hold the complete OUT view.", nameof(pixels));
        }

        if (_animation is { } frames)
        {
            DrawTiles(pixels, frames[_frame].Tiles);
            return;
        }

        if (IsDead)
        {
            // c47c fills (8,8)–(311,151), the whole view, with colour 0, then ab9d draws the skull.
            pixels[..(ViewWidth * ViewHeight)].Clear();
            DrawSkull(pixels);
            return;
        }

        if (_dungeon is { } dungeon)
        {
            new DungeonView(pixels, _handoff.Adapter).Draw(dungeon);
            return;
        }

        if (_interior is { } interior && _townTiles is { } tiles)
        {
            interior.Draw(pixels, tiles);
            return;
        }

        DrawTiles(pixels, _showPollTiles ? _pollTiles : null);
    }

    private void DrawTiles(Span<byte> pixels, byte[]? shown)
    {
        for (int row = 0; row < ViewRows; row++)
        {
            for (int column = 0; column < ViewColumns; column++)
            {
                byte tile = shown is null ? ViewTile(column, row) : shown[row * ViewColumns + column];
                for (int y = 0; y < OutTileSet.Size; y++)
                {
                    int start = (row * OutTileSet.Size + y) * ViewWidth + column * OutTileSet.Size;
                    _tiles.Row(tile, y, _waterPhase).CopyTo(pixels[start..]);
                }
            }
        }
    }

    // ab9d: 95 rows of four words from DS:1a14, most significant bit first (masks DS:19ec), drawn
    // from screen (128,31) in the line colour [3a70]: 15 for EGA and Tandy, 3 for CGA.
    private void DrawSkull(Span<byte> pixels)
    {
        const int Left = 128 - 8, Top = 31 - 8;
        byte ink = _handoff.Adapter == VideoAdapter.Cga ? (byte)3 : (byte)15;
        var bitmap = OutData.Skull;
        for (int row = 0; row < OutData.SkullRows; row++)
        {
            for (int word = 0; word < OutData.SkullWords; word++)
            {
                int bits = bitmap[row * OutData.SkullWords + word];
                for (int bit = 0; bit < 16; bit++)
                {
                    if ((bits & (0x8000 >> bit)) != 0)
                    {
                        pixels[(Top + row) * ViewWidth + Left + 16 * word + bit] = ink;
                    }
                }
            }
        }
    }

    private byte ViewTile(int column, int row)
    {
        var point = OutMap.Wrap(Position.X + column - CenterColumn, Position.Y + row - CenterRow);
        return _survival.TileAt(point, firstObject: 0);
    }
}
