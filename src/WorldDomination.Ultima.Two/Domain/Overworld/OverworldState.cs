using System.Buffers.Binary;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The world state of Ultima II outside combat: the <c>PLAYER</c> record, the current map, its monsters and talk block, the position and the four
/// neighbour cells the step rules read. It is the portable form of the variables <c>[0]</c>, <c>[1]</c>, <c>[12]</c>-<c>[18]</c>, <c>[25]</c>, <c>[26]</c>,
/// <c>[26a]-[26d]</c>, <c>[472]-[476]</c> and the file letter. Evidence: docs/ultima2/exe/ULTIMAII-state.md, "Game state outside the record".
/// </summary>
public sealed class OverworldState
{
    /// <summary>The columns of the map view (<c>4aad-4ae5</c>).</summary>
    public const int ViewColumns = 20;

    /// <summary>The rows of the map view.</summary>
    public const int ViewRows = 10;

    /// <summary>The view mode after a world-map turn (<c>0c2b</c>): the view wraps around the 64 x 64 map.</summary>
    public const byte WrapViewMode = 0xff;

    /// <summary>The view mode inside a village, town or castle (<c>3441</c>, <c>0c1f</c>): cells outside the map show view value 4.</summary>
    public const byte SubMapViewMode = 4;

    /// <summary>The first avatar tile; the avatar is <c>0x78 + 2 * class</c> (<c>080d-0815</c>) and any avatar below it is a vehicle (<c>33a7-33ac</c>).</summary>
    public const byte OnFootAvatarBase = 0x78;

    private const byte WrapMask = 0x3f;
    private const int PlayerColumn = 9;
    internal const int ViewLeftOffset = PlayerColumn;
    private const int PlayerRow = 5;
    internal const int ViewTopOffset = PlayerRow;
    private const byte RocketStamp = 0x50;
    private const byte PassFood = 0x10;
    private const int FoodBytes = 3;
    private const int TimerCount = 4;
    private const int NegateTimeTimerIndex = 3;
    private const int MovementBlockTimerIndex = 1;
    private const int AttackBlockTimerIndex = 0;
    private const int ActionBlockTimerIndex = 2;

    private readonly byte[] _player;
    private readonly byte[] _view = new byte[ViewColumns * ViewRows];
    private readonly byte[] _timers = new byte[TimerCount];

    private OverworldState(IGameFileStore store, byte[] player, LoadedMaps maps)
    {
        Store = store;
        _player = player;
        Map = maps.Map;
        Monsters = maps.Monsters;
        Talk = new byte[MonsterBlock.Size];
    }

    /// <summary>The era number <c>[49]</c> (the destination number on a planet).</summary>
    public byte Era
    {
        get => _player[PlayerOffsets.Era];
        internal set => _player[PlayerOffsets.Era] = value;
    }

    /// <summary>The map within the era <c>[4a]</c>: 0 world map, 1 village, 2 town, 3 castle, 4 tower, 5 dungeon.</summary>
    public byte MapNumber
    {
        get => _player[PlayerOffsets.Map];
        internal set => _player[PlayerOffsets.Map] = value;
    }

    /// <summary>The destination number <c>[6d]</c>; 0 is Earth. While it is not 0 nothing is written to disk.</summary>
    public byte Destination
    {
        get => _player[PlayerOffsets.Destination];
        internal set => _player[PlayerOffsets.Destination] = value;
    }

    /// <summary>The player x on the current map, <c>[0]</c>.</summary>
    public byte X { get; internal set; }

    /// <summary>The player y on the current map, <c>[1]</c>.</summary>
    public byte Y { get; internal set; }

    /// <summary>The tile the player is drawn as, <c>[13]</c>: <c>0x78 + 2 * class</c> on foot, or a vehicle (<c>0x22</c>, <c>0x24</c> ship, <c>0x26</c> plane, <c>0x28</c> rocket).</summary>
    public byte AvatarTile { get; internal set; }

    /// <summary>The view mode <c>[12]</c>: <see cref="WrapViewMode"/> on the world map, otherwise the value shown outside the map.</summary>
    public byte ViewMode { get; internal set; }

    /// <summary>The view value of the terrain under the player, <c>[14]</c>.</summary>
    public byte TerrainUnderPlayer { get; private set; }

    /// <summary>The view value of the cell north of the player, <c>[15]</c>.</summary>
    public byte NorthView { get; private set; }

    /// <summary>The view value of the cell south of the player, <c>[16]</c>.</summary>
    public byte SouthView { get; private set; }

    /// <summary>The view value of the cell east of the player, <c>[17]</c>.</summary>
    public byte EastView { get; private set; }

    /// <summary>The view value of the cell west of the player, <c>[18]</c>.</summary>
    public byte WestView { get; private set; }

    /// <summary>The dungeon or tower level <c>[25]</c> (not saved); set to 0 on entry.</summary>
    public byte DungeonLevel { get; internal set; }

    /// <summary>
    /// The facing step in x in a tower or dungeon, <c>[2]</c>: a signed byte (1, 0 or -1) that the forward step adds to the x position (<c>288c-2895</c>); set to 1 on entry
    /// (<c>349f</c>, <c>350f</c>), so the player faces east.
    /// </summary>
    public byte FacingX { get; internal set; }

    /// <summary>The facing step in y, <c>[3]</c> (<c>2899-28a2</c>); set to 0 on entry (<c>349a</c>, <c>350c</c>).</summary>
    public byte FacingY { get; internal set; }

    /// <summary>The step toggle <c>[26]</c>: XOR <c>0xff</c> after every accepted step (<c>09e9</c>), cleared by any other command (<c>09f7</c>).</summary>
    public byte StepToggle { get; internal set; }

    /// <summary>The countdown <c>[26a]</c> set by <c>N</c>egate time (<c>3c26-3c28</c>); while it is not 0 monsters do not move (<c>219c</c>). Counted down by <see cref="EndTurn"/>.</summary>
    public byte NegateTimeTimer
    {
        get => _timers[NegateTimeTimerIndex];
        internal set => _timers[NegateTimeTimerIndex] = value;
    }

    /// <summary>The countdown <c>[26b]</c> that blocks movement while it is not 0 (<c>2520-2538</c>); counted down by <see cref="EndTurn"/>.</summary>
    public byte MovementBlockTimer
    {
        get => _timers[MovementBlockTimerIndex];
        internal set => _timers[MovementBlockTimerIndex] = value;
    }

    /// <summary>The countdown <c>[26c]</c> that stops the player attacking while it is not 0 (<c>2ba6-2bad</c>); set by the monster special at <c>0f09</c>, counted down by <see cref="EndTurn"/>.</summary>
    public byte AttackBlockTimer
    {
        get => _timers[AttackBlockTimerIndex];
        internal set => _timers[AttackBlockTimerIndex] = value;
    }

    /// <summary>The countdown <c>[26d]</c> that costs the player the whole turn while it is not 0 (<c>08a0-08c5</c>); set at <c>0f85</c>, counted down by <see cref="EndTurn"/>.</summary>
    public byte ActionBlockTimer
    {
        get => _timers[ActionBlockTimerIndex];
        internal set => _timers[ActionBlockTimerIndex] = value;
    }

    /// <summary>Which file family the loaders read.</summary>
    public MapFileFamily Family { get; internal set; }

    /// <summary>The current map.</summary>
    public WorldMap Map { get; internal set; }

    /// <summary>The monsters of the current map.</summary>
    public MonsterBlock Monsters { get; internal set; }

    /// <summary>The talk block (<c>TLKX##</c>, 0x100 bytes) loaded when a village, town or castle is entered.</summary>
    public byte[] Talk { get; internal set; }

    internal IGameFileStore Store { get; }

    /// <summary>The raw <c>PLAYER</c> record bytes the state works on.</summary>
    internal byte[] PlayerBytes => _player;

    /// <summary>The tile the view shows at a cell of the 20 x 10 view (the player's own cell shows the avatar).</summary>
    public byte ViewCell(int column, int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, ViewColumns);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, ViewRows);
        return _view[(row * ViewColumns) + column];
    }

    /// <summary>The <c>PLAYER</c> record as it stands now.</summary>
    public PlayerRecord ToPlayerRecord()
    {
        PlayerRecord.TryRead(_player, out var record);
        return record!; // The record is exactly RecordSize bytes, so TryRead always succeeds.
    }

    /// <summary>
    /// Starts the world from a saved record, as the boot code does (<c>0807-086c</c>): loads the map and monsters, sets the avatar from the class,
    /// clears the four timers, moves to the saved position, stamps the parked rocket and builds the first view (with the view mode still 0). The view mode starts at 0 because the data segment bytes DS:0000-0035 are all zero in the file (docs/ultima2/exe/ULTIMAII-data.md, "Data segment map"). The game never writes a record with a map of 4 or more (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Saving"), so the jump to the dungeon loop at <c>0873-087a</c> is not reached from a start.
    /// </summary>
    public static OverworldFault? TryStart(PlayerRecord record, IGameFileStore store, out OverworldState? state)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(store);
        byte[] player = record.ToBytes();
        var fault = TryLoad(store, MapFileFamily.Era, player[PlayerOffsets.Era], player[PlayerOffsets.Map], out var maps);
        if (fault is not null)
        {
            state = null;
            return fault;
        }

        state = new OverworldState(store, player, maps!)
        {
            AvatarTile = (byte)(OnFootAvatarBase + (2 * player[PlayerOffsets.Class])),
            X = player[PlayerOffsets.SavedX],
            Y = player[PlayerOffsets.SavedY]
        };
        var stampFault = state.StampParkedRocket(requireFlag: true);
        if (stampFault is not null)
        {
            state = null;
            return stampFault;
        }

        state.RefreshView();
        state.ViewMode = WrapViewMode;
        return null;
    }

    /// <summary>
    /// Reads the map and monster files for a map (<c>2290-22bf</c>) without changing anything. <paramref name="era"/> is the destination number on a planet.
    /// </summary>
    internal static OverworldFault? TryLoad(IGameFileStore store, MapFileFamily family, byte era, byte map, out LoadedMaps? maps)
    {
        maps = null;
        var names = MapFileNames.ForLoad(family, era, map);
        byte[]? mapBytes = store.ReadHead(names.Map, WorldMap.Size);
        if (mapBytes is null || !WorldMap.TryCreate(mapBytes, out var worldMap))
        {
            return new OverworldFault(OverworldFaultKind.FileUnreadable, names.Map);
        }

        byte[]? monsterBytes = store.ReadHead(names.Monsters, MonsterBlock.Size);
        if (monsterBytes is null || !MonsterBlock.TryCreate(monsterBytes, out var monsters))
        {
            return new OverworldFault(OverworldFaultKind.FileUnreadable, names.Monsters);
        }

        maps = new LoadedMaps(worldMap!, monsters!);
        return null;
    }

    /// <summary>Reads the talk block (<c>22d5-22fc</c>) without changing anything.</summary>
    internal OverworldFault? TryLoadTalk(MapFileFamily family, byte era, byte map, out byte[]? talk)
    {
        var names = MapFileNames.ForLoad(family, era, map);
        talk = Store.ReadHead(names.Talk, MonsterBlock.Size);
        return talk is null ? new OverworldFault(OverworldFaultKind.FileUnreadable, names.Talk) : null;
    }

    /// <summary>
    /// Stamps the rocket avatar value <c>0x50</c> at the parked-rocket cell (<c>0832-084a</c>, <c>2453-246f</c>). <paramref name="requireFlag"/> is true for the boot
    /// code, which tests the parked-rocket flag <c>[69]</c>, and false for the leave-a-map code, which has already tested the destination.
    /// </summary>
    internal OverworldFault? StampParkedRocket(bool requireFlag)
    {
        if (requireFlag && _player[PlayerOffsets.RocketFlag] == 0)
        {
            return null;
        }

        byte x = _player[PlayerOffsets.RocketX];
        byte y = _player[PlayerOffsets.RocketY];
        if (!WorldMap.Contains(x, y))
        {
            return new OverworldFault(OverworldFaultKind.PositionOutOfMap, string.Empty);
        }

        Map.SetTile(x, y, RocketStamp);
        return null;
    }

    /// <summary>
    /// Writes the world to disk (<c>save_map_monsters_player</c>, <c>22fd-2361</c>): the map and the monsters under the era-family names, then the 0x100-byte
    /// record. Does nothing while a destination is set (<c>22fd-2304</c>). Callers set the saved position first, as every caller does.
    /// </summary>
    internal OverworldFault? SaveWorld()
    {
        if (Destination != 0)
        {
            return null;
        }

        _player[PlayerOffsets.SavedX] = X;
        _player[PlayerOffsets.SavedY] = Y;
        var names = MapFileNames.ForSave(Era, MapNumber);
        if (!Store.WriteHead(names.Map, Map.ToBytes()))
        {
            return new OverworldFault(OverworldFaultKind.FileUnwritable, names.Map);
        }

        if (!Store.WriteHead(names.Monsters, Monsters.ToBytes()))
        {
            return new OverworldFault(OverworldFaultKind.FileUnwritable, names.Monsters);
        }

        return SavePlayerOnly();
    }

    /// <summary>Writes only the 0x100-byte <c>PLAYER</c> record (<c>2474-247d</c>).</summary>
    internal OverworldFault? SavePlayerOnly() =>
        Store.WriteHead(MapFileNames.Player, _player)
            ? null
            : new OverworldFault(OverworldFaultKind.FileUnwritable, MapFileNames.Player);

    /// <summary>Death (<c>player_dies</c>, <c>0c62-0c7c</c>): clears hit points, food, experience and gold.</summary>
    internal void Die() => Array.Clear(_player, PlayerOffsets.DeathClearStart, PlayerOffsets.DeathClearLength);

    /// <summary>
    /// Rebuilds the map view around the player and the five cells the step rules read (<c>5ab1-5c6d</c>): the view value of each cell is
    /// <c>(tile >> 1) and 0xfe</c>; with <see cref="WrapViewMode"/> the view wraps around the map, otherwise a cell outside 0-63 shows the view mode value.
    /// The original also marks unchanged cells with bit 7 so the drawing skips them; that is screen caching and is not modelled.
    /// </summary>
    public void RefreshView()
    {
        bool wrap = ViewMode == WrapViewMode;
        byte left = (byte)(X - PlayerColumn);
        byte top = (byte)(Y - PlayerRow);
        for (int row = 0; row < ViewRows; row++)
        {
            for (int column = 0; column < ViewColumns; column++)
            {
                byte x = (byte)(left + column);
                byte y = (byte)(top + row);
                _view[(row * ViewColumns) + column] = wrap
                    ? WorldMap.ViewValue(Map.TileAt((byte)(x & WrapMask), (byte)(y & WrapMask)))
                    : x >= WorldMap.Side || y >= WorldMap.Side ? ViewMode : WorldMap.ViewValue(Map.TileAt(x, y));
            }
        }

        TerrainUnderPlayer = Cell(PlayerColumn, PlayerRow);
        NorthView = Cell(PlayerColumn, PlayerRow - 1);
        SouthView = Cell(PlayerColumn, PlayerRow + 1);
        WestView = Cell(PlayerColumn - 1, PlayerRow);
        EastView = Cell(PlayerColumn + 1, PlayerRow);
        _view[(PlayerRow * ViewColumns) + PlayerColumn] = AvatarTile;
    }

    /// <summary>
    /// One step command: moves one cell, checks the neighbour view value from the last <see cref="RefreshView"/> and either keeps the step, puts it back,
    /// leaves the sub-map or steps through the era gate (<c>094f-09f1</c>, <c>2423</c>). The caller redraws and runs the turn afterwards.
    /// </summary>
    public StepResult Step(Direction direction) => StepRules.Step(this, direction);

    /// <summary>Every command but a step clears the step toggle <c>[26]</c> first (<c>0942</c>, <c>0901</c>, <c>09f7</c>).</summary>
    public void ClearStepToggle() => StepToggle = 0;

    /// <summary>The main loop stores every key it reads in <c>[5d]</c> (<c>0936</c>); the byte is saved with the record.</summary>
    public void RecordKey(byte key) => _player[PlayerOffsets.LastKey] = key;

    /// <summary>The game speed <c>[74]</c> is part of the record (<c>get_key</c> changes it there, <c>4f8e-4fb0</c>), so every save keeps it.</summary>
    public void RecordSpeed(ushort speed) => BinaryPrimitives.WriteUInt16LittleEndian(_player.AsSpan(PlayerOffsets.Speed), speed);

    /// <summary>
    /// The food a pass costs when it comes from the space bar or from the idle time-out (<c>090c-0933</c>): <c>SBB AL,0x0a</c> with <c>DAS</c> on the low byte, which takes BCD
    /// 10 from <c>[53]-[55]</c>. A borrow out of the top byte kills the player (<c>0930</c>). The <c>P</c> command does not do this (<c>3dbc</c>).
    /// </summary>
    /// <returns>False when the player starved: the record is then cleared like <c>player_dies</c>.</returns>
    public bool ConsumePassFood()
    {
        if (Bcd.Subtract(_player.AsSpan(PlayerOffsets.Food, FoodBytes), PassFood))
        {
            return true;
        }

        Die();
        return false;
    }

    /// <summary>The <c>E</c>nter command (<c>cmd_E_enter</c>, <c>3389</c>).</summary>
    public EnterResult Enter() => MapEntry.Enter(this);

    /// <summary>
    /// The tail of a turn (<c>0c1c-0c5f</c>): the view mode becomes 4, or <see cref="WrapViewMode"/> on the world map, where the era gate then moves
    /// (<c>0c30</c>); then the four countdowns <c>[26b]</c>, <c>[26c]</c>, <c>[26d]</c>, <c>[26a]</c> each lose 1 while above 0. The monster part of the turn
    /// (<c>0a6d-0c1a</c>) belongs to the combat milestone.
    /// </summary>
    public OverworldFault? EndTurn()
    {
        ViewMode = SubMapViewMode;
        OverworldFault? fault = null;
        if (MapNumber == 0)
        {
            ViewMode = WrapViewMode;
            fault = EraGate.Tick(this);
        }

        for (int i = 0; i < TimerCount; i++)
        {
            if (_timers[i] != 0)
            {
                _timers[i]--;
            }
        }

        return fault;
    }

    private byte Cell(int column, int row) => _view[(row * ViewColumns) + column];
}
