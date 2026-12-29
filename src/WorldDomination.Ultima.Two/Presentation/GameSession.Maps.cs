using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

public sealed partial class GameSession
{
    // U2-H3 (#268): the explored world map (F2) and the seen cells of the tower or dungeon level (F3). Both read the sidecar's worldCells and mapCells, which are filled whether or not
    // the ShowMaps extra is on; the overlays are read only and the game is paused while one is open (as for the settings screen).
    private enum MapOverlay
    {
        None,
        World,
        Dungeon,
        Conversations
    }

    // The kinds of cell the F3 map draws, in legend order (the player last).
    private enum MapCellKind
    {
        Wall,
        Door,
        SecretDoor,
        Floor,
        Marker,
        LadderDown,
        LadderUp,
        LadderBoth,
        Player
    }

    private const int EraMapStride = 8;
    private const int DungeonTitleRow = 0;
    private const int DungeonFooterRow = 24;
    private const int DungeonCellPixels = 10;
    private const int DungeonGridX = (ScreenComposer.Width - (PlayerSidecar.LevelSide * DungeonCellPixels)) / 2;
    private const int DungeonGridY = 8;
    private const int MarkerInset = 6;
    private const int MarkerArtColour = 0xff55ff;
    private const byte WallColour = 0x07;
    private const byte PlayerColour = 0x0f;
    private const int DungeonLegendRow = 21;
    private const int WorldLegendRow = 2;
    private const int PlayerBlockX = 24;
    private const int KeySwatchX = 16;
    private const int KeySwatchCells = 4;

    private PlayerSidecar _sidecar = PlayerSidecar.Create(string.Empty);
    private MapOverlay _overlay;
    private int _overlayLevel;
    private bool _worldKey;
    private (int Era, byte X, byte Y)? _markedAt;
    private readonly CgaVideo _overlayVideo = new();
    private readonly TextScreen _overlayText = new();
    private readonly List<(MapCellKind Kind, int X, int Y, int Cell, MapFacing? Facing)> _mapArt = [];

    /// <summary>True while the world map or the tower and dungeon map is open.</summary>
    public bool MapOverlayOpen => _overlay != MapOverlay.None;

    /// <summary>F2: opens the explored world map of the current era; does nothing while the <c>showMaps</c> extra is off, off Earth, or on any screen but the world.</summary>
    public void ShowWorldMap()
    {
        if (_enhancements.ShowMaps && CanOpenOverlay() && _world is { } world && CurrentPeriod(world) is { } era && WorldMapOf(world, era) is not null)
        {
            _overlay = MapOverlay.World;
            _worldKey = false;
            Render();
        }
    }

    /// <summary>F3: opens the map of the tower or dungeon level the player is on; does nothing while the extra is off or when not inside a tower or dungeon.</summary>
    public void ShowDungeonMap()
    {
        if (_enhancements.ShowMaps && CanOpenOverlay() && _world is { } world && InDungeon && CurrentPeriod(world) is not null)
        {
            _overlay = MapOverlay.Dungeon;
            _overlayLevel = world.DungeonLevel;
            Render();
        }
    }

    private bool CanOpenOverlay() => _settings is null && !QuitOnKey && _stage == Stage.World && _overlay == MapOverlay.None;

    // Page Up and Page Down change the level of the tower or dungeon map (a tower is counted from the ground, so up is the higher number there); any other key closes.
    private void PressOverlay(ushort key)
    {
        if (_overlay == MapOverlay.Conversations)
        {
            PressLog(key);
        }
        else if (_overlay == MapOverlay.World && (_worldKey || key == BiosKeys.Character('L') || key == BiosKeys.Character('l')))
        {
            _worldKey = !_worldKey;
        }
        else if (_overlay == MapOverlay.Dungeon && key is BiosKeys.PageUp or BiosKeys.PageDown)
        {
            int up = _world!.MapNumber == TowerMapNumber ? 1 : -1;
            _overlayLevel = Math.Clamp(_overlayLevel + (key == BiosKeys.PageUp ? up : -up), 0, PlayerSidecar.LevelCount - 1);
        }
        else
        {
            _overlay = MapOverlay.None;
            _keys.Clear();
        }
    }

    private const byte TowerMapNumber = 4;
    private const byte DungeonMapNumber = 5;

    // The sidecar's map number of a tower or dungeon (U2-H3, #304): era * 8 + map of the lowest era whose map has the same layout (the dungeon, map 5: of the lowest era with a file, #305), so eras with the same map share one memory and
    // the towers, which differ, stay apart. The layout is hashed from the map file as it is on disk, once for each era and map (DungeonLayout), not from the live map.
    private int MapKey(OverworldState world)
    {
        if (!ReferenceEquals(_keySidecar, _sidecar))
        {
            _keySidecar = _sidecar;
            _mapKeys.Clear();
        }

        if (_mapKeys.TryGetValue((world.Era, world.MapNumber), out int cached))
        {
            return cached;
        }

        string?[] hashes = new string?[PlayerSidecar.EraCount];
        for (int era = 0; era < hashes.Length; era++)
        {
            var names = MapFileNames.ForLoad(MapFileFamily.Era, (byte)era, world.MapNumber);
            hashes[era] = _store.ReadHead(names.Map, DungeonMap.Size) is { } bytes ? DungeonLayout.Hash(bytes) : null;
        }

        // An older sidecar kept the memory once for each era: fold each of them into the shared one. The old entries stay in the file. The dungeon (map 5) is one memory for every era with a
        // file, its walls differing or not (owner ruling 2026-12-27: eras 1 and 2 to 4 differ in two level 15 wall cells, an authoring slip), under the lowest such era's key; the other maps share by layout.
        bool everyEra = world.MapNumber == DungeonMapNumber;
        int shared = DungeonLayout.CanonicalEra(hashes, world.Era, everyEra);
        int key = (shared * EraMapStride) + world.MapNumber;
        for (int era = shared + 1; era < hashes.Length; era++)
        {
            if (hashes[era] is not null && (everyEra || hashes[era] == hashes[shared]))
            {
                _exploredUnsaved |= _sidecar.MergeMap((era * EraMapStride) + world.MapNumber, key);
            }
        }

        _mapKeys[(world.Era, world.MapNumber)] = key;
        return key;
    }

    private PlayerSidecar? _keySidecar;
    private readonly Dictionary<(int Era, int Map), int> _mapKeys = [];

    private (int Era, WorldMap? Map)? _eraMapCache;

    private WorldMap? WorldMapOf(OverworldState world, int era)
    {
        if (world.MapNumber == 0)
        {
            return world.Map;
        }

        if (_eraMapCache is { } cached && cached.Era == era)
        {
            return cached.Map;
        }

        // In a village, town, castle, tower or dungeon the loaded map is that one; the world map of the era is read from its file.
        var names = MapFileNames.ForLoad(MapFileFamily.Era, (byte)era, 0);
        var loaded = _store.ReadHead(names.Map, WorldMap.Size) is { } bytes && WorldMap.TryCreate(bytes, out var map) ? map : null;
        _eraMapCache = (era, loaded);
        return loaded;
    }

    // Whenever the world view is drawn on the world map, its 20 x 10 cells count as explored. Only when the character moved or the era changed, as the cells depend on nothing else.
    private void MarkWorldSeen(OverworldState world)
    {
        if (world.MapNumber != 0 || CurrentPeriod(world) is not { } era || _markedAt == (era, world.X, world.Y))
        {
            return;
        }

        _markedAt = (era, world.X, world.Y);
        foreach (var (x, y) in WorldViewport.Cells(world.X, world.Y, wrap: world.ViewMode == OverworldState.WrapViewMode))
        {
            _sidecar.MarkWorldCellSeen(era, x, y);
        }
    }

    // Tower and dungeon cells marked since the sidecar was last written (U2-H3, #303).
    private bool _exploredUnsaved;

    /// <summary>
    /// Writes the sidecar when tower or dungeon cells were marked since it was last written; a failure is left in <see cref="SidecarPlayerFile.SidecarProblem"/> and does not throw.
    /// The game calls it when the window closes; the session itself calls it when the Avatar leaves a tower or dungeon.
    /// </summary>
    public void SaveExplored()
    {
        if (!_exploredUnsaved || _world is not { } world)
        {
            return;
        }

        _exploredUnsaved = false;
        (_playerFile as SidecarPlayerFile)?.SaveSidecar(world.ToPlayerRecord());
    }

    // Every way out of a tower or dungeon: the map changes (X)it, the last ladder up), or the Avatar dies, or the world is left for another screen. Checked once a frame.
    private void SaveExploredOnLeaving()
    {
        if (_exploredUnsaved && (_world is null || _stage == Stage.Dead || !InDungeon))
        {
            SaveExplored();
        }
    }

    // The cells of the level that the first-person view just drew count as seen; those drawn again are marked again, which is a no-op.
    private void MarkDungeonSeen(OverworldState world)
    {
        if (CurrentPeriod(world) is null)
        {
            return;
        }

        var view = DungeonState.Viewpoint(world);
        var cells = DungeonState.Cells(world);
        var here = DungeonSeen.Locate(world.X, world.Y);
        foreach (var (x, y) in DungeonSeen.Cells(cells, view))
        {
            if (x == PlayerSidecar.LevelSide)
            {
                _exploredUnsaved |= _sidecar.MarkEastWallSeen(MapKey(world), view.Level, y);
            }
            else
            {
                _exploredUnsaved |= _sidecar.MarkMapCellSeen(MapKey(world), view.Level, x, y);
            }

            // A secret door joins the map as a door once the Avatar stands in it or a monster (the cell's monster nibble) is seen in it.
            byte cell = cells.CellAt((byte)view.Level, (byte)x, (byte)y);
            if ((cell & SecretDoor) == SecretDoor && ((x, y) == here || (cell & DungeonCell.MonsterNibbleMask) != 0))
            {
                var (dx, dy) = DungeonSeen.Locate((byte)x, (byte)y);
                _exploredUnsaved |= _sidecar.MarkDoorKnown(MapKey(world), view.Level, dx, dy);
            }
        }
    }

    private const byte SecretDoor = DungeonCell.Solid | DungeonCell.Door | DungeonCell.Hidden;

    private bool IsKnownSecretDoor(OverworldState world, byte cell, int x, int y) =>
        (cell & SecretDoor) == SecretDoor && _sidecar.IsDoorKnown(MapKey(world), _overlayLevel, x, y);

    private const int StrikeColour = 0xffffff;

    // A known secret door: a door with a white S on it and a line through the S. The S is the screen font's, one font pixel to a share of the cell.
    private static void DrawStruckS(DungeonMapArt.FillRect fill, int x, int y, int cell)
    {
        var mask = ScreenFont.Glyph((byte)'S', out int top);
        int size = ScreenFont.CellSize;
        for (int row = 0; row < mask.Length; row++)
        {
            for (int column = 0; column < size; column++)
            {
                if ((mask[row] & (0x80 >> column)) != 0)
                {
                    int left = column * cell / size, upper = (top + row) * cell / size;
                    fill(x + left, y + upper, Math.Max(1, ((column + 1) * cell / size) - left), Math.Max(1, ((top + row + 1) * cell / size) - upper), StrikeColour);
                }
            }
        }

        fill(x, y + (cell / 2), cell, 1, StrikeColour);
    }
    // The helm's map shows the whole world map, so the era's cells all count as explored and are written at once.
    private void RevealWorld(OverworldState world)
    {
        if (world.MapNumber != 0 || CurrentPeriod(world) is not { } era || !_sidecar.MarkAllWorldCellsSeen(era))
        {
            return;
        }

        (_playerFile as SidecarPlayerFile)?.SaveSidecar(world.ToPlayerRecord());
    }

    private void RenderOverlay()
    {
        var world = _world!;
        if (_overlay == MapOverlay.World)
        {
            if (_worldKey)
            {
                DrawWorldKey(world);
                _composer.Compose(DisplayMode.Cga, _overlayText, _overlayVideo);
                return;
            }

            int era = CurrentPeriod(world) ?? 0;
            var map = WorldMapOf(world, era) ?? WorldMap.Empty;
            (int, int)? player = world.MapNumber == 0 ? (world.X, world.Y) : null;
            HelmMap.DrawExplored(_overlayVideo, map, (x, y) => _sidecar.IsWorldCellSeen(era, x, y), player);
            _overlayText.Reset();
            _overlayText.SetCursor(0, 0);
            _overlayText.Print($"WORLD MAP: {TimePeriodSymbols.Names[era]}");
            _overlayText.SetCursor(TextScreen.Columns - "ANY KEY: CLOSE".Length, 0);
            _overlayText.Print("ANY KEY: CLOSE");
            DrawWorldLegend(player is not null);
            _composer.Compose(DisplayMode.Cga, _overlayText, _overlayVideo);
            return;
        }

        if (_overlay == MapOverlay.Conversations)
        {
            DrawConversationLog();
        }
        else
        {
            DrawDungeonOverlay(world);
        }

        _composer.Compose(DisplayMode.Text, _overlayText, _overlayVideo);
        if (_overlay == MapOverlay.Dungeon)
        {
            PaintDungeonMap();
        }
    }

    private void DrawDungeonOverlay(OverworldState world)
    {
        var cells = DungeonState.Cells(world);
        _overlayText.Reset();
        PutOverlay(0, DungeonTitleRow, $"{(world.MapNumber == TowerMapNumber ? "TOWER" : "DUNGEON")} MAP   LEVEL {_overlayLevel:00}", PlayerColour);
        _mapArt.Clear();
        HashSet<MapCellKind> shown = [];
        for (int y = 0; y < PlayerSidecar.LevelSide; y++)
        {
            // Column 16 is the east wall. The game reads x = 16 as cell (0, y + 1), the west wall of the next row (DungeonSeen.Locate), but it is a different face: it has its own memory, so
            // seeing the east wall does not draw the west wall.
            for (int x = 0; x <= PlayerSidecar.LevelSide; x++)
            {
                var (cx, cy) = DungeonSeen.Locate((byte)x, (byte)y);
                bool seenHere = x == PlayerSidecar.LevelSide
                    ? _sidecar.IsEastWallSeen(MapKey(world), _overlayLevel, y)
                    : _sidecar.IsMapCellSeen(MapKey(world), _overlayLevel, cx, cy);
                if (seenHere)
                {
                    byte cell = cells.CellAt((byte)_overlayLevel, (byte)x, (byte)y);
                    var kind = IsKnownSecretDoor(world, cell, cx, cy) ? MapCellKind.SecretDoor : KindOf(cell);
                    _mapArt.Add((kind, DungeonGridX + (x * DungeonCellPixels), DungeonGridY + (y * DungeonCellPixels), DungeonCellPixels, null));
                    shown.Add(kind);
                }
            }
        }

        MapFacing? you = null;
        if (_overlayLevel == world.DungeonLevel)
        {
            var (px, py) = DungeonSeen.Locate(world.X, world.Y);
            you = Facing(world);
            _mapArt.Add((MapCellKind.Player, DungeonGridX + (px * DungeonCellPixels), DungeonGridY + (py * DungeonCellPixels), DungeonCellPixels, you));
        }

        DrawDungeonLegend(shown, you);
        PutOverlay(0, DungeonFooterRow, "PGUP/PGDN: LEVEL  ANY OTHER KEY: CLOSE", WallColour);
    }

    // The map is painted over the composed frame: the Ultima I map art (DungeonMapArt) is true colour, which the text screen cannot draw.
    private void PaintDungeonMap()
    {
        int[] pixels = _composer.Pixels;
        void Fill(int x, int y, int width, int height, int colour)
        {
            int left = Math.Max(x, 0), right = Math.Min(x + width, ScreenComposer.Width);
            for (int row = Math.Max(y, 0); row < Math.Min(y + height, ScreenComposer.Height); row++)
            {
                for (int column = left; column < right; column++)
                {
                    pixels[(row * ScreenComposer.Width) + column] = unchecked((int)0xFF000000) | colour;
                }
            }
        }

        foreach (var (kind, x, y, cell, facing) in _mapArt)
        {
            switch (kind)
            {
                case MapCellKind.Wall:
                    DungeonMapArt.DrawWall(Fill, x, y, cell);
                    break;
                case MapCellKind.Door:
                    DungeonMapArt.DrawDoor(Fill, x, y, cell);
                    break;
                case MapCellKind.SecretDoor:
                    DungeonMapArt.DrawDoor(Fill, x, y, cell);
                    DrawStruckS(Fill, x, y, cell);
                    break;
                case MapCellKind.Floor:
                    DungeonMapArt.DrawOpen(Fill, x, y, cell);
                    break;
                case MapCellKind.Marker:
                    DungeonMapArt.DrawOpen(Fill, x, y, cell);
                    int inset = cell * MarkerInset / DungeonMapArt.DesignCell;
                    Fill(x + inset, y + inset, cell - (2 * inset), cell - (2 * inset), MarkerArtColour);
                    break;
                case MapCellKind.LadderDown:
                    DungeonMapArt.DrawLadder(Fill, x, y, cell, up: false, down: true);
                    break;
                case MapCellKind.LadderUp:
                    DungeonMapArt.DrawLadder(Fill, x, y, cell, up: true, down: false);
                    break;
                case MapCellKind.LadderBoth:
                    DungeonMapArt.DrawLadder(Fill, x, y, cell, up: true, down: true);
                    break;
                default:
                    DungeonMapArt.DrawPlayer(Fill, x, y, cell, facing!.Value);
                    break;
            }
        }
    }

    // The margins either side of the world map are four columns wide: the player block on the left, what a blank cell means on the right. The helm draws water blank, so a blank cell is
    // water or a cell not seen yet. The terrain patterns are the helm's own and are not named here.
    private void DrawWorldLegend(bool playerShown)
    {
        if (playerShown)
        {
            PutOverlay(0, WorldLegendRow, "YOU", WallColour);
            for (int dy = 0; dy < HelmMap.OverlayRowPixels; dy++)
            {
                for (int dx = 0; dx < 4; dx++)
                {
                    _overlayVideo.OrPixel(PlayerBlockX + dx, (WorldLegendRow * 8) + 2 + dy);
                }
            }
        }

        PutOverlay(0, WorldLegendRow + 2, "L:", WallColour);
        PutOverlay(0, WorldLegendRow + 3, "KEY", WallColour);
        string[] blank = ["DARK", "=SEA", "OR", "NOT", "SEEN"];
        for (int i = 0; i < blank.Length; i++)
        {
            PutOverlay(TextScreen.Columns - 4, WorldLegendRow + i, blank[i], WallColour);
        }
    }

    // L opens the map key: every pattern the helm draws for a terrain, with its name. The names are the first entries of the game's own place list (water, marsh, grass, woods, mountains, village,
    // towne, tower, castle, dungeon, sign; docs/ultima2/exe/ULTIMAII-data.md), taken in the order of the tile bytes 0, 4, 8, 0c, 10, 14 and up. Grass (8) and mountains (10) are confirmed by the monster rules; marsh and
    // woods follow from the order (docs/ultima2/exe/ULTIMAII-overworld.md, "Names"). The helm draws every place tile with the same pattern.
    private void DrawWorldKey(OverworldState world)
    {
        _overlayVideo.Clear();
        _overlayText.Reset();
        PutOverlay(0, 0, $"WORLD MAP KEY: {TimePeriodSymbols.Names[CurrentPeriod(world) ?? 0]}", WallColour);
        (byte Tile, string Label)[] entries = [(0x04, "MARSH"), (0x08, "GRASS"), (0x0c, "WOODS"), (0x10, "MOUNTAINS"), (0x14, "VILLAGE, TOWN, TOWER,")];
        int row = 3;
        PutOverlay(5, row, "BLANK: WATER, OR NOT SEEN YET", WallColour);
        row += 2;
        foreach (var (tile, label) in entries)
        {
            HelmMap.DrawSwatch(_overlayVideo, tile, KeySwatchX, (row * 8) + 2, KeySwatchCells);
            PutOverlay(5, row, label, WallColour);
            row += 2;
        }

        PutOverlay(5, row - 1, "CASTLE, DUNGEON OR SIGN", WallColour);
        row += 1;
        for (int dy = 0; dy < HelmMap.OverlayRowPixels; dy++)
        {
            for (int dx = 0; dx < 4 * KeySwatchCells; dx++)
            {
                _overlayVideo.OrPixel(KeySwatchX + dx, (row * 8) + 2 + dy);
            }
        }

        PutOverlay(5, row, "YOU", WallColour);
        PutOverlay(0, 24, "ANY KEY: BACK TO THE MAP", WallColour);
    }

    private static readonly Dictionary<MapCellKind, string> KindNames = new()
    {
        [MapCellKind.Wall] = "WALL",
        [MapCellKind.Door] = "DOOR",
        [MapCellKind.SecretDoor] = "SECRET DOOR",
        [MapCellKind.Floor] = "FLOOR",
        [MapCellKind.Marker] = "MARKER",
        [MapCellKind.LadderDown] = "LADDER DOWN",
        [MapCellKind.LadderUp] = "LADDER UP",
        [MapCellKind.LadderBoth] = "LADDER BOTH"
    };

    private const int LegendColumns = 40;
    private const int LegendGap = 2;

    // As Ultima I's map legend: one entry for each kind of cell on the level shown, packed in rows two spaces apart, the swatch in the map's own art (an 8 x 8 cell) and the name in
    // the text colour; the player's arrow comes last. Nothing is listed that the level does not show.
    private void DrawDungeonLegend(HashSet<MapCellKind> shown, MapFacing? you)
    {
        List<(MapCellKind Kind, string Name)> entries = [.. shown.OrderBy(k => k).Select(k => (k, KindNames[k]))];
        if (you is not null)
        {
            entries.Add((MapCellKind.Player, "YOU"));
        }

        int row = DungeonLegendRow;
        int used = 0;
        foreach (var (kind, name) in entries)
        {
            int width = 2 + name.Length;
            int start = used == 0 ? 0 : used + LegendGap;
            if (start + width > LegendColumns)
            {
                row++;
                start = 0;
            }

            _mapArt.Add((kind, start * ScreenFont.CellSize, row * ScreenFont.CellSize, ScreenFont.CellSize, kind == MapCellKind.Player ? you : null));
            PutOverlay(start + 2, row, name, WallColour);
            used = start + width;
        }
    }

    private void PutOverlay(int column, int row, string text, byte colour)
    {
        _overlayText.SetCursor(column, row);
        _overlayText.Attribute = colour;
        _overlayText.Print(text);
    }

    // A hidden door looks like the wall it is in, as the game draws it.
    private static MapCellKind KindOf(byte cell)
    {
        if ((cell & DungeonCell.Solid) != 0)
        {
            return (cell & DungeonCell.Door) != 0 && (cell & DungeonCell.Hidden) == 0 ? MapCellKind.Door : MapCellKind.Wall;
        }

        bool down = (cell & DungeonCell.LadderDown) != 0;
        bool up = (cell & DungeonCell.LadderUp) != 0;
        if (down || up)
        {
            return down && up ? MapCellKind.LadderBoth : down ? MapCellKind.LadderDown : MapCellKind.LadderUp;
        }

        return (cell & DungeonCell.Marker) != 0 ? MapCellKind.Marker : MapCellKind.Floor;
    }

    private static MapFacing Facing(OverworldState world) => (unchecked((sbyte)world.FacingX), unchecked((sbyte)world.FacingY)) switch
    {
        (1, _) => MapFacing.East,
        (-1, _) => MapFacing.West,
        (_, 1) => MapFacing.South,
        _ => MapFacing.North
    };
}
