using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed class OutSession
{
    // OUT 1000:c3ca, c2ec and c31c; docs/exe/OUT.EXE.md.
    private const int ViewColumns = 19, ViewRows = 9;
    private const int CenterColumn = ViewColumns / 2, CenterRow = ViewRows / 2;
    private const int FirstMonsterTile = 19, LastBlockingMonsterTile = 47;
    private const int LongitudeSeamShift = 77;
    private const int StatusMaximum = 9999; // OUT 1000:bc8f–bdfb.
    public const int ViewWidth = ViewColumns * OutTileSet.Size;
    public const int ViewHeight = ViewRows * OutTileSet.Size;
    private readonly OutMap _map;
    private readonly OutTileSet _tiles;
    private readonly OutHandoff _handoff;
    private readonly PlayerSlotStorage? _storage;
    private SlotReplacementSnapshot? _occupant;
    private OutRecord _record;
    private int _waterPhase;

    public OutZone Zone { get; } = OutZone.Overworld;
    public (int X, int Y) Position => _record.Position;
    public uint Turns { get; private set; }
    public int HitPoints => Math.Min(_record.HitPoints, StatusMaximum);
    public int Food => Math.Min(_record.Food, StatusMaximum);
    public int Experience => Math.Min(_record.Experience, StatusMaximum);
    public int Coins => Math.Min(_record.Coins, StatusMaximum);

    private OutSession(OutHandoff handoff, OutRecord record, OutMap map, OutTileSet tiles,
        PlayerSlotStorage? storage, SlotReplacementSnapshot? occupant)
    {
        _handoff = handoff;
        _record = record;
        _map = map;
        _tiles = tiles;
        _storage = storage;
        _occupant = occupant;
        Turns = record.Turns;
    }

    // GEN 1000:1643 -> OUT 1000:03e9/8dae: re-read only the selected record, not inuse.u1.
    // Interior assets and clock/RNG are not needed until their own gameplay slices.
    public static OutSession Start(OutHandoff handoff, Func<string, int, byte[]> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        string playerFile = SaveSlot.FileName(handoff.Slot);
        byte[] bytes = readFile(playerFile, PlayerRecord.Size);
        if (bytes.Length != PlayerRecord.Size)
        {
            throw new InvalidDataException($"{playerFile}: Invalid save size.");
        }

        var record = new OutRecord(new PlayerRecord(bytes), playerFile);
        return StartOverworld(handoff, record, readFile);
    }

    /// <summary>Loads the selected active save separately from read-only game assets.</summary>
    public static OutSession Start(
        OutHandoff handoff, PlayerSlotStorage storage, Func<string, int, byte[]> readAsset)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(readAsset);
        var slot = storage.ReadForUpdate(handoff.Slot, out var record, out var occupant);
        string playerFile = SaveSlot.FileName(handoff.Slot);
        if (record is null)
        {
            throw new IOException($"{playerFile}: {slot.Problem ?? "Save slot no longer exists"}.");
        }

        return StartOverworld(handoff, new OutRecord(record, playerFile), readAsset, storage, occupant);
    }

    private static OutSession StartOverworld(OutHandoff handoff, OutRecord record, Func<string, int, byte[]> readAsset,
        PlayerSlotStorage? storage = null, SlotReplacementSnapshot? occupant = null)
    {
        string tileFile = OutTileSet.FileName(handoff.Adapter);
        var tiles = new OutTileSet(handoff.Adapter, readAsset(tileFile, OutTileSet.FileSize(handoff.Adapter)));
        var map = new OutMap(readAsset(OutMap.FileName, OutMap.FileSize));
        return new(handoff, record, map, tiles, storage, occupant);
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
        var (dx, dy) = direction switch
        {
            OutDirection.West => (-1, 0),
            OutDirection.East => (1, 0),
            OutDirection.North => (0, -1),
            OutDirection.South => (0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };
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

    /// <summary>Renders the 304 × 144 view as row-major palette indices, without the host border.</summary>
    public void DrawView(Span<byte> pixels)
    {
        if (pixels.Length < ViewWidth * ViewHeight)
        {
            throw new ArgumentException("The buffer must hold the complete OUT view.", nameof(pixels));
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
