using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Interiors;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>Runs OUT commands against the active player, with transient interior state kept out of the record.</summary>
public sealed class OutSession
{
    // OUT 1000:c3ca, c2ec and c31c; docs/exe/OUT.EXE.md.
    private const int ViewColumns = 19, ViewRows = 9;
    private const int CenterColumn = ViewColumns / 2, CenterRow = ViewRows / 2;
    private const int FirstMonsterTile = 19, LastBlockingMonsterTile = 47;
    private const int LongitudeSeamShift = 77;
    private const int StatusMaximum = 9999; // OUT 1000:bc8f–bdfb.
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
    private OutExecutable? _executable;
    private DungeonData? _dungeonData;
    private DungeonRun? _dungeon;
    private InteriorVisit? _interior;
    private byte[]? _interiorLayouts;
    private TownTileSet? _townTiles;
    private SlotReplacementSnapshot? _occupant;
    private OutRecord _record;
    private int _waterPhase;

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
    /// <summary>Current OUT turn count, including the previously saved turns.</summary>
    public uint Turns { get; private set; }
    /// <summary>Displayed hit points.</summary>
    public int HitPoints => Math.Min(_record.HitPoints, StatusMaximum);
    /// <summary>Displayed food.</summary>
    public int Food => Math.Min(_record.Food, StatusMaximum);
    /// <summary>Displayed experience.</summary>
    public int Experience => Math.Min(_record.Experience, StatusMaximum);
    /// <summary>Displayed coin count.</summary>
    public int Coins => Math.Min(_record.Coins, StatusMaximum);

    private OutSession(
        OutHandoff handoff,
        OutRecord record,
        OutMap map,
        OutTileSet tiles,
        Func<string, int, byte[]> readAsset,
        TimeProvider? clock,
        PlayerSlotStorage? storage,
        SlotReplacementSnapshot? occupant)
    {
        _handoff = handoff;
        _record = record;
        _map = map;
        _tiles = tiles;
        _readAsset = readAsset;
        _clock = clock ?? TimeProvider.System;
        _storage = storage;
        _occupant = occupant;
        Turns = record.Turns;
    }

    // GEN 1000:1643 -> OUT 1000:03e9/8dae: re-read only the selected record, not inuse.u1.
    /// <summary>Loads a selected record and read-only game assets without enabling saving.</summary>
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
            occupant);
    }

    private static OutSession StartOverworld(
        OutHandoff handoff,
        OutRecord record,
        Func<string, int, byte[]> readAsset,
        TimeProvider? clock,
        PlayerSlotStorage? storage = null,
        SlotReplacementSnapshot? occupant = null)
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
            occupant);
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
        _dungeon = null;
        _interior = null;
        Turns = _record.Turns;
        _waterPhase = 0;
    }

    /// <summary>Runs Q: saves the pre-command record and keeps playing. Returns an error message, or null on success.</summary>
    public string? Save()
    {
        string? problem;
        try
        {
            if (Zone != OutZone.Overworld) // OUT 1000:5b54, DS:8b9a must be zero.
            {
                problem = "Only allowed outdoors.";
            }
            else if (_storage is null || _occupant is null)
            {
                problem = "Save writing is not available.";
            }
            else
            {
                _occupant = _storage.UpdateSlot(_record.Snapshot(Turns), _occupant);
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
        if (_dungeon is not null)
        {
            throw new InvalidOperationException("Use dungeon commands underground.");
        }

        var (dx, dy) = direction switch
        {
            OutDirection.West => (-1, 0),
            OutDirection.East => (1, 0),
            OutDirection.North => (0, -1),
            OutDirection.South => (0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };
        if (_interior is { } interior)
        {
            var step = interior.Move(dx, dy);
            if (step == OutMoveResult.ExitedInterior)
            {
                // 2ead changes the zone, not the overworld coordinates in the record.
                _interior = null;
            }

            AfterCommand();
            return step;
        }

        int x = Position.X + dx;
        var target = OutMap.Wrap(x, Position.Y + dy);
        var result = CheckMovement(TileAt(target, firstObject: 1), _record.Vehicle);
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
                DespawnMonsters(previous);
            }
        }

        AfterCommand();
        return result;
    }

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
        OutEnterResult result;
        try
        {
            result = Zone == OutZone.Overworld ? TryEnterLocation(dungeonsOnly) : new OutEnterResult.NothingToEnter();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            result = new OutEnterResult.Unavailable(ex.Message);
        }

        AfterCommand();
        return result;
    }

    private OutEnterResult TryEnterLocation(bool dungeonsOnly)
    {
        var executable = _executable ?? OutExecutable.Read(_readAsset(OutExecutable.FileName, OutExecutable.FileSize));
        if (executable is null || (dungeonsOnly && (_dungeonData ??= DungeonData.Read(executable)) is null))
        {
            return new OutEnterResult.Unavailable(
                dungeonsOnly ? "Unsupported OUT.EXE dungeon tables." : "Unsupported OUT.EXE location tables.");
        }

        _executable = executable;
        int location = executable.LocationAt(Position);
        if (location == 0)
        {
            return new OutEnterResult.NothingToEnter();
        }

        if (location >= OutExecutable.FirstDungeon)
        {
            return TryEnterDungeon(executable, location);
        }

        if (dungeonsOnly || location >= OutExecutable.FirstLandmark)
        {
            return new OutEnterResult.OtherLocation();
        }

        return TryEnterInterior(executable, location);
    }

    private OutEnterResult TryEnterDungeon(OutExecutable executable, int location)
    {
        _dungeonData ??= DungeonData.Read(executable);
        if (_dungeonData is null || executable.LocationName(location) is not { } name)
        {
            return new OutEnterResult.Unavailable("Unsupported OUT.EXE dungeon tables.");
        }

        _dungeon = new(
            _dungeonData,
            Position,
            _record.Seed,
            _clock);
        return new OutEnterResult.Entered(OutZone.Dungeon, name);
    }

    private OutEnterResult TryEnterInterior(OutExecutable executable, int location)
    {
        if (executable.LocationName(location) is not { } name)
        {
            return new OutEnterResult.Unavailable("Invalid OUT.EXE location name.");
        }

        var layouts = _interiorLayouts ?? _readAsset(InteriorVisit.LayoutFileName, InteriorVisit.LayoutFileSize);
        if (layouts.Length != InteriorVisit.LayoutFileSize)
        {
            return new OutEnterResult.Unavailable($"{InteriorVisit.LayoutFileName}: expected {InteriorVisit.LayoutFileSize} bytes.");
        }

        if (_townTiles is null)
        {
            var adapter = _handoff.Adapter;
            string fileName = TownTileSet.FileName(adapter);
            int size = TownTileSet.FileSize(adapter);
            byte[] bytes = _readAsset(fileName, size);
            if (bytes.Length != size)
            {
                return new OutEnterResult.Unavailable($"{fileName}: expected {size} bytes.");
            }

            _townTiles = new TownTileSet(adapter, (byte[])bytes.Clone());
        }

        if (InteriorVisit.Create(
                executable,
                layouts,
                location) is not { } visit)
        {
            return new OutEnterResult.Unavailable("Invalid OUT.EXE interior actor table.");
        }

        _interiorLayouts ??= (byte[])layouts.Clone();
        _interior = visit;
        return new OutEnterResult.Entered(visit.Zone, name);
    }

    /// <summary>Runs a navigation command underground, taking one turn even for blocked or failed attempts.</summary>
    public DungeonCommandResult NavigateDungeon(DungeonCommand command)
    {
        if (_dungeon is not { } dungeon)
        {
            return DungeonCommandResult.NotInDungeon;
        }

        var (dx, dy) = DungeonRun.Delta(dungeon.Facing);
        var result = command switch
        {
            DungeonCommand.Forward => dungeon.Forward() ? DungeonCommandResult.Moved : DungeonCommandResult.Blocked,
            DungeonCommand.TurnLeft => Turn(dungeon, (dy, -dx)),
            DungeonCommand.TurnRight => Turn(dungeon, (-dy, dx)),
            DungeonCommand.TurnAround => Turn(dungeon, (-dx, -dy)),
            DungeonCommand.Search => dungeon.Search() ? DungeonCommandResult.FoundDoor : DungeonCommandResult.FoundNothing,
            DungeonCommand.Climb => dungeon.Climb(),
            DungeonCommand.Pass => DungeonCommandResult.Passed,
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
        if (result == DungeonCommandResult.Exited)
        {
            // The overworld position and vehicle never left the record. HP rewards belong to #13.
            _dungeon = null;
        }

        AfterCommand();
        return result;
    }

    private static DungeonCommandResult Turn(DungeonRun dungeon, (int X, int Y) direction)
    {
        dungeon.Turn(direction);
        return DungeonCommandResult.Turned;
    }

    private void AfterCommand()
    {
        // OUT 1000:9054. Spawns, actor turns, food, and timed pass belong to #9.
        if (Zone == OutZone.Overworld)
        {
            _waterPhase = (_waterPhase + 1) % OutTileSet.Size;
        }

        Turns = unchecked(Turns + 1);
    }

    // OUT 1000:04af: preserve the order of the checks and the inclusive 19–47 range.
    private static OutMoveResult CheckMovement(byte tile, OutVehicle vehicle) => tile switch
    {
        >= FirstMonsterTile and <= LastBlockingMonsterTile => OutMoveResult.Monster,
        OutMap.Mountains => OutMoveResult.Mountains,
        OutMap.Water when vehicle is not (OutVehicle.Raft or OutVehicle.Frigate or OutVehicle.Aircar) => OutMoveResult.Water,
        OutMap.Water => OutMoveResult.Moved,
        OutMap.Woods when vehicle == OutVehicle.Aircar => OutMoveResult.Woods,
        _ when vehicle == OutVehicle.Frigate => OutMoveResult.FrigateNeedsWater,
        _ when vehicle == OutVehicle.Raft => OutMoveResult.RaftNeedsWater,
        _ when vehicle > OutVehicle.Aircar => OutMoveResult.CannotMoveOnLand,
        _ => OutMoveResult.Moved
    };

    private void DespawnMonsters(int continent)
    {
        // 86e1 removes by coordinate via b58e (starting at index 1).
        for (int i = 1; i < _record.Objects.Count; i++)
        {
            var item = _record.Objects[i];
            if (item.Tile >= FirstMonsterTile && OutMap.Continent(item.Position) == continent)
            {
                _record.RemoveObjectAt(item.Position);
                i--;
            }
        }
    }

    private byte TileAt((int X, int Y) point, int firstObject)
    {
        for (int i = firstObject; i < _record.Objects.Count; i++)
        {
            var item = _record.Objects[i];
            if (item.Position == point)
            {
                return item.Tile;
            }
        }
        return _map.TileAt(point);
    }

    /// <summary>Renders the active 304 × 144 view as row-major palette indices, without the host border.</summary>
    public void DrawView(Span<byte> pixels)
    {
        if (pixels.Length < ViewWidth * ViewHeight)
        {
            throw new ArgumentException("The buffer must hold the complete OUT view.", nameof(pixels));
        }

        if (_dungeon is { } dungeon && _dungeonData is { } data)
        {
            new DungeonView(
                data,
                pixels,
                _handoff.Adapter).Draw(dungeon);
            return;
        }

        if (_interior is { } interior && _townTiles is { } tiles)
        {
            interior.Draw(pixels, tiles);
            return;
        }

        for (int row = 0; row < ViewRows; row++)
        {
            for (int column = 0; column < ViewColumns; column++)
            {
                var point = OutMap.Wrap(Position.X + column - CenterColumn, Position.Y + row - CenterRow);
                byte tile = TileAt(point, firstObject: 0);
                for (int y = 0; y < OutTileSet.Size; y++)
                {
                    int start = (row * OutTileSet.Size + y) * ViewWidth + column * OutTileSet.Size;
                    _tiles.Row(tile, y, _waterPhase).CopyTo(pixels[start..]);
                }
            }
        }
    }
}
