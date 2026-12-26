using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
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

    private const int EraMapStride = 8;
    private const int DungeonGridColumn = 4;
    private const int DungeonGridRow = 4;
    private const int DungeonTitleRow = 1;
    private const int DungeonFooterRow = 23;
    private const byte WallColour = 0x07;
    private const byte DoorColour = 0x0e;
    private const byte LadderColour = 0x0a;
    private const byte MarkerColour = 0x0d;
    private const byte FloorColour = 0x08;
    private const byte PlayerColour = 0x0f;
    private const int DungeonLegendRow = 20;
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

    // The sidecar's map number of a tower or dungeon: the towers and dungeons of different eras are different maps.
    private static int MapKey(OverworldState world) => (world.Era * EraMapStride) + world.MapNumber;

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

    // The cells of the level that the first-person view just drew count as seen; those drawn again are marked again, which is a no-op.
    private void MarkDungeonSeen(OverworldState world)
    {
        if (CurrentPeriod(world) is null)
        {
            return;
        }

        var view = DungeonState.Viewpoint(world);
        foreach (var (x, y) in DungeonSeen.Cells(DungeonState.Cells(world), view))
        {
            _sidecar.MarkMapCellSeen(MapKey(world), view.Level, x, y);
        }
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
    }

    private void DrawDungeonOverlay(OverworldState world)
    {
        var cells = DungeonState.Cells(world);
        _overlayText.Reset();
        PutOverlay(0, DungeonTitleRow, $"{(world.MapNumber == TowerMapNumber ? "TOWER" : "DUNGEON")} MAP   LEVEL {_overlayLevel:00}", PlayerColour);
        HashSet<(char, byte, string)> shown = [];
        for (int y = 0; y < PlayerSidecar.LevelSide; y++)
        {
            for (int x = 0; x < PlayerSidecar.LevelSide; x++)
            {
                if (_sidecar.IsMapCellSeen(MapKey(world), _overlayLevel, x, y))
                {
                    var (glyph, colour) = Glyph(cells.CellAt((byte)_overlayLevel, (byte)x, (byte)y));
                    PutOverlay(DungeonGridColumn + (x * 2), DungeonGridRow + y, glyph.ToString(), colour);
                    shown.Add((glyph, colour, GlyphNames[glyph]));
                }
            }
        }

        char? you = null;
        if (_overlayLevel == world.DungeonLevel)
        {
            var (px, py) = DungeonSeen.Locate(world.X, world.Y);
            you = FacingGlyph(world);
            PutOverlay(DungeonGridColumn + (px * 2), DungeonGridRow + py, you.Value.ToString(), PlayerColour);
        }

        DrawDungeonLegend(shown, you);
        PutOverlay(0, DungeonFooterRow, "PGUP/PGDN: LEVEL", WallColour);
        PutOverlay(0, DungeonFooterRow + 1, "ANY OTHER KEY: CLOSE", WallColour);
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
    // towne, tower, castle, dungeon, sign; docs/exe/ULTIMAII-data.md), taken in the order of the tile bytes 0, 4, 8, 0c, 10, 14 and up. Grass (8) and mountains (10) are confirmed by the monster rules; marsh and
    // woods follow from the order (docs/exe/ULTIMAII-overworld.md, "Names"). The helm draws every place tile with the same pattern.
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

    private static readonly Dictionary<char, string> GlyphNames = new()
    {
        ['#'] = "WALL",
        ['+'] = "DOOR",
        ['.'] = "FLOOR",
        ['*'] = "MARKER",
        ['D'] = "LADDER DOWN",
        ['K'] = "LADDER UP",
        ['X'] = "LADDER BOTH"
    };

    private const string LegendOrder = "#+.*DKX";
    private const int LegendColumns = 40;
    private const int LegendGap = 2;

    // As Ultima I's map legend: one "letter name" entry for each kind of cell on the level shown (the letter in its own colour, the name in the text colour), packed into rows two
    // spaces apart; the player's arrow comes last with the way the player faces. Nothing is listed that the level does not show.
    private void DrawDungeonLegend(HashSet<(char Glyph, byte Colour, string Name)> shown, char? you)
    {
        List<(char Glyph, byte Colour, string Name)> entries = [.. shown.OrderBy(e => LegendOrder.IndexOf(e.Glyph, StringComparison.Ordinal))];
        if (you is { } arrow)
        {
            entries.Add((arrow, PlayerColour, "YOU"));
        }

        int row = DungeonLegendRow;
        int used = 0;
        foreach (var (glyph, colour, name) in entries)
        {
            int width = 2 + name.Length;
            int start = used == 0 ? 0 : used + LegendGap;
            if (start + width > LegendColumns)
            {
                row++;
                start = 0;
            }

            PutOverlay(start, row, glyph.ToString(), colour);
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

    // # a wall (a hidden door looks the same), + a door, D a ladder down, K a ladder up, X both, * a marker, . open floor.
    private static (char Glyph, byte Colour) Glyph(byte cell)
    {
        if ((cell & DungeonCell.Solid) != 0)
        {
            return (cell & DungeonCell.Door) != 0 && (cell & DungeonCell.Hidden) == 0 ? ('+', DoorColour) : ('#', WallColour);
        }

        bool down = (cell & DungeonCell.LadderDown) != 0;
        bool up = (cell & DungeonCell.LadderUp) != 0;
        if (down || up)
        {
            return (down && up ? 'X' : down ? 'D' : 'K', LadderColour);
        }

        return (cell & DungeonCell.Marker) != 0 ? ('*', MarkerColour) : ('.', FloorColour);
    }

    private static char FacingGlyph(OverworldState world) => (unchecked((sbyte)world.FacingX), unchecked((sbyte)world.FacingY)) switch
    {
        (1, _) => '>',
        (-1, _) => '<',
        (_, 1) => 'V',
        _ => '^'
    };
}
