using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H3 (#268): the explored world map (F2) and the tower and dungeon map (F3).
public sealed partial class GameSessionTests
{
    private const int DungeonMapKey = (2 * 8) + 5; // Era 2, map 5.
    private static readonly int White = CgaColors.Palette1[3];
    private const int UltimaOneFloor = unchecked((int)0xFF000066);
    private const int UltimaOneWall = unchecked((int)0xFFAAAAAA);
    private const int UltimaOneDoor = unchecked((int)0xFFAA5500);
    private const int UltimaOneLadder = unchecked((int)0xFF55FF55);
    private const int UltimaOnePlayer = unchecked((int)0xFFFFFF55);
    private const int UltimaOneMarker = unchecked((int)0xFFFF55FF);

    // Whether any pixel of grid cell (cx, cy) of the F3 map has the colour: the grid is 10 pixel cells from (80, 8).
    private static bool CellHas(GameSession session, int cx, int cy, int colour) => Region(session, 80 + (cx * 10), 8 + (cy * 10), 10, colour);

    // The legend swatch at a text row and column is an 8 x 8 cell.
    private static bool SwatchHas(GameSession session, int row, int column, int colour) => Region(session, column * 8, row * 8, 8, colour);

    private static bool Region(GameSession session, int left, int top, int side, int colour) =>
        Enumerable.Range(top, side).Any(py => Enumerable.Range(left, side).Any(px => session.Pixels[(py * 320) + px] == colour));

    [Fact]
    public void WorldMap_SwitchOff_TheKeyDoesNothing_ButCellsAreRemembered()
    {
        // Arrange.
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = [.. session.Pixels];

        // Act.
        session.ShowWorldMap();
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(before);
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsWorldCellSeen(2, 20, 20).ShouldBeTrue();
        _sidecarFile.GetSidecar(session.World.ToPlayerRecord()).IsWorldCellSeen(2, 40, 40).ShouldBeFalse();
    }

    [Fact]
    public void WorldMap_SwitchOn_ShowsOnlyTheCellsThatWereInTheView_AndAnyKeyClosesIt()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        int[] game = [.. session.Pixels];
        byte food = session.World.ToPlayerRecord().ToBytes()[Food];

        // Act.
        session.ShowWorldMap();

        // Assert: a cell's first pixel is lit exactly when the cell was seen.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("WORLD MAP: B.C.");
        session.TextRow(2).ShouldStartWith("YOU");
        session.TextRow(2).TrimEnd().ShouldEndWith("DARK");
        session.TextRow(6).TrimEnd().ShouldEndWith("SEEN");
        int seen = 0;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                bool lit = session.Pixels[((HelmMap.OverlayOriginY + (y * HelmMap.OverlayRowPixels)) * 320) + HelmMap.OverlayOriginX + (x * 4) + 1] == White;
                lit.ShouldBe(sidecar.IsWorldCellSeen(2, x, y));
                seen += lit ? 1 : 0;
            }
        }

        seen.ShouldBe(200);
        session.Advance(TimeSpan.FromSeconds(5));
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(game);
        session.World.ToPlayerRecord().ToBytes()[Food].ShouldBe(food);
    }

    [Fact]
    public void WorldMap_MarksThePlayerWithASolidBlock()
    {
        // Arrange: nothing but the starting view is seen, and the tiles have no ink in the cell's last pixel column except through the block.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();

        // Assert: all 12 pixels of the player's cell.
        int x = session.World!.X;
        int y = session.World.Y;
        for (int dy = 0; dy < 3; dy++)
        {
            for (int dx = 0; dx < 4; dx++)
            {
                session.Pixels[((HelmMap.OverlayOriginY + (y * 3) + dy) * 320) + HelmMap.OverlayOriginX + (x * 4) + dx].ShouldBe(White);
            }
        }
    }

    [Fact]
    public void WorldMap_AfterTheHelm_ShowsTheWholeMap_AndItIsRemembered()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => ViewingHelmMap());
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();
        int lit = Enumerable.Range(0, 64 * 64).Count(i => session.Pixels[((HelmMap.OverlayOriginY + (i / 64 * 3)) * 320) + HelmMap.OverlayOriginX + (i % 64 * 4)] == White);
        var next = WithSidecar(() => StartedWorld(), keepFolder: true);

        // Assert: the first pixel of every dense tile is lit, whether or not it was ever in view, and a new session of the character knows the whole era.
        lit.ShouldBe(545); // The 544 dense cells of the helm test map (x <= y / 4), and the player block over a blank cell.
        var loaded = _sidecarFile!.GetSidecar(next.World!.ToPlayerRecord());
        loaded.IsWorldCellSeen(2, 0, 0).ShouldBeTrue();
        loaded.IsWorldCellSeen(2, 63, 63).ShouldBeTrue();
        loaded.IsWorldCellSeen(1, 0, 0).ShouldBeFalse();
    }

    [Fact]
    public void WorldMap_LShowsTheKeyOfPatterns_AnyKeyGoesBackToTheMap_AndTheNextKeyCloses()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.ShowWorldMap();
        session.TextRow(4).ShouldStartWith("L:");

        // Act and assert: the key page names the patterns and draws each one beside its name.
        PressAndAdvance(session, BiosKeys.Character('L'));
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).TrimEnd().ShouldBe("WORLD MAP KEY: B.C.");
        string[] names = ["BLANK: WATER, OR NOT SEEN YET", "MARSH", "GRASS", "WOODS", "MOUNTAINS", "VILLAGE, TOWN, TOWER,", "CASTLE, DUNGEON OR SIGN", "YOU"];
        string page = string.Join('\n', Enumerable.Range(0, 25).Select(row => session.TextRow(row).Trim()));
        names.ShouldAllBe(name => page.Contains(name, StringComparison.Ordinal));
        session.TextRow(24).TrimEnd().ShouldBe("ANY KEY: BACK TO THE MAP");
        int Lit(int row) => Enumerable.Range(16, 16).Sum(x => Enumerable.Range(0, 3).Count(dy => session.Pixels[((((row * 8) + 2) + dy) * 320) + x] == White));
        Lit(5).ShouldBe(8); // Marsh: two pixels in each of four cells.
        Lit(7).ShouldBe(8); // Grass.
        Lit(9).ShouldBe(16); // Woods: four pixels in each cell.
        Lit(11).ShouldBe(32); // Mountains: eight pixels in each cell.
        Lit(3).ShouldBe(0); // Blank has no swatch.
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("WORLD MAP: B.C.");
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void WorldMap_WithoutASidecarFile_StillWorksForTheRun()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
    }

    [Fact]
    public void WorldMap_FromInsideAVillage_ShowsTheWorldMapOfTheEra_WithoutAMarkerAndWithoutRecordingTheVillage()
    {
        // Arrange: a village (map 1) of era 2 with the world map's file in the store.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheVillage());
        session.World!.MapNumber.ShouldBe((byte)1);
        PressAndAdvance(session, BiosKeys.Character(' '));
        var sidecar = _sidecarFile!.GetSidecar(session.World.ToPlayerRecord());
        int seenBefore = Enumerable.Range(0, 4096).Count(i => sidecar.IsWorldCellSeen(2, i % 64, i / 64));

        // Act: walk about in the village, then open the map.
        PressAndAdvance(session, BiosKeys.Right);
        PressAndAdvance(session, BiosKeys.Right);
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        Enumerable.Range(0, 4096).Count(i => sidecar.IsWorldCellSeen(2, i % 64, i / 64)).ShouldBe(seenBefore);
    }

    [Fact]
    public void WorldMap_OnAnotherPlanet_DoesNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnPlanet());

        // Act.
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void WorldMap_WhileTheSettingsScreenIsOpen_DoesNothing_AndF1ClosesAnOpenMap()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);
        session.ToggleSettings();

        // Act and assert.
        session.ShowWorldMap();
        session.MapOverlayOpen.ShouldBeFalse();
        session.ToggleSettings();
        session.ShowWorldMap();
        session.MapOverlayOpen.ShouldBeTrue();
        session.ToggleSettings();
        session.MapOverlayOpen.ShouldBeFalse();
        session.SettingsOpen.ShouldBeTrue();
    }

    [Fact]
    public void WorldMap_AtTheTitle_DoesNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = NewSession(null);

        // Act.
        session.ShowWorldMap();
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void DungeonMap_Outdoors_DoesNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);

        // Act.
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void DungeonMap_SwitchOff_RecordsTheLitCells_ButTheKeyDoesNothing()
    {
        // Arrange.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Act.
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 1, session.World.X, session.World.Y).ShouldBeFalse();
    }

    [Fact]
    public void DungeonMap_SwitchOn_ShowsTheSeenCellsOfTheLevel_AndPageKeysMoveToOtherLevelsWithTheirOwnMemory()
    {
        // Arrange: lit on level 0.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));
        int x = session.World!.X;
        int y = session.World.Y;
        byte food = session.World.ToPlayerRecord().ToBytes()[Food];

        // Act.
        session.ShowDungeonMap();

        // Assert: the title, the player's arrow on its cell, floor cells ahead and nothing where it has not looked.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 00");
        CellHas(session, x, y, UltimaOnePlayer).ShouldBeTrue();
        CellHas(session, x + 3, y, UltimaOneFloor).ShouldBeTrue();
        CellHas(session, x + 9, y, UltimaOneFloor).ShouldBeFalse();
        CellHas(session, 6, 12, UltimaOneFloor).ShouldBeFalse();

        // The legend is Ultima I's: only the kinds of cell the level shows, a swatch and a name, the player's arrow last.
        session.TextRow(21).ShouldContain("FLOOR");
        session.TextRow(21).ShouldNotContain("MARKER");
        session.TextRow(21).ShouldContain("YOU");
        SwatchHas(session, 21, 0, UltimaOneFloor).ShouldBeTrue();
        session.TextRow(24).ShouldStartWith("PGUP/PGDN: LEVEL");

        // Act: down one level, which nothing has seen yet, then up again.
        session.Press(BiosKeys.PageDown);
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 01");
        Enumerable.Range(0, 16).ShouldAllBe(cx => Enumerable.Range(0, 16).All(cy => !CellHas(session, cx, cy, UltimaOneFloor)));
        Enumerable.Range(21, 3).ShouldAllBe(row => session.TextRow(row).Trim().Length == 0);
        session.Press(BiosKeys.PageUp);
        session.Press(BiosKeys.PageUp);

        // Assert: level 0 is the lowest, the memory is still there, and any other key closes without a turn.
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 00");
        CellHas(session, x, y, UltimaOnePlayer).ShouldBeTrue();
        session.Press(BiosKeys.Character('Z'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.World.ToPlayerRecord().ToBytes()[Food].ShouldBe(food);
    }

    [Fact]
    public void DungeonMap_PageDownStopsAtLevel15()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Act.
        for (int i = 0; i < 20; i++)
        {
            session.Press(BiosKeys.PageDown);
        }

        // Assert.
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 15");
    }

    // Each cell kind is drawn with Ultima I's map art: a grey wall (a hidden door too), a brown door, blue floor, a green ladder, a magenta marker on floor.
    [Theory]
    [InlineData((byte)0x00, UltimaOneFloor)]
    [InlineData((byte)0x20, UltimaOneLadder)]
    [InlineData((byte)0x10, UltimaOneLadder)]
    [InlineData((byte)0x30, UltimaOneLadder)]
    [InlineData((byte)0x40, UltimaOneMarker)]
    [InlineData((byte)0x80, UltimaOneWall)]
    [InlineData((byte)0xc0, UltimaOneDoor)]
    [InlineData((byte)0xe0, UltimaOneWall)]
    public void DungeonMap_CellKinds_AreDrawnWithUltimaOnesArt(byte kind, int colour)
    {
        // Arrange: the cell ahead of the player is of the kind.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, kind);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, x + 1, y, colour).ShouldBeTrue();
    }

    [Fact]
    public void DungeonMap_LegendNamesEveryKindShown()
    {
        // Arrange: one of each kind in the corridor ahead.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        byte[] kinds = [0x00, 0x40, 0x20, 0x10, 0x30, 0x00, 0xc0, 0x80];
        for (int i = 0; i < kinds.Length; i++)
        {
            SetCell(session, x + 1 + i, y, kinds[i]);
            if (i < 6)
            {
                SetCell(session, x + 1 + i, y - 1, i == 3 ? (byte)0xc0 : (byte)0x80);
                SetCell(session, x + 1 + i, y + 1, 0x80);
            }
        }

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert: the legend runs to three rows of swatch and name, in the legend order.
        string legend = string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow));
        foreach (string name in new[] { "WALL", "DOOR", "FLOOR", "MARKER", "LADDER DOWN", "LADDER UP", "LADDER BOTH", "YOU" })
        {
            legend.ShouldContain(name);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void DungeonMap_PlayerArrow_IsDrawnWhateverWayThePlayerFaces(int turns)
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int i = 0; i < turns; i++)
        {
            PressAndAdvance(session, BiosKeys.Left);
        }

        // Act.
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, session.World!.X, session.World.Y, UltimaOnePlayer).ShouldBeTrue();
    }

    [Fact]
    public void DungeonMap_SecretDoorWithAMonsterInIt_IsShownAsAStruckS()
    {
        // Arrange: a secret door ahead with a monster standing in it.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, 0xe1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, x + 1, y, unchecked((int)0xFFFFFFFF)).ShouldBeTrue();
        string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow)).ShouldContain("SECRET DOOR");
    }

    [Fact]
    public void DungeonMap_SecretDoorNobodyHasBeenIn_IsStillDrawnAsAWall()
    {
        // Arrange: a secret door ahead, with no monster in it and the Avatar not in it.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, 0xe0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert: grey wall art, no white S, and no SECRET DOOR in the legend.
        CellHas(session, x + 1, y, unchecked((int)0xFFAAAAAA)).ShouldBeTrue();
        CellHas(session, x + 1, y, unchecked((int)0xFFFFFFFF)).ShouldBeFalse();
        string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow)).ShouldNotContain("SECRET DOOR");
    }

    [Fact]
    public void DungeonMap_EastWall_IsDrawnInColumnSixteen()
    {
        // Arrange: the east wall of the player's row is the level's cell (0, y + 1), as the game reads x = 16; it has been seen.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));
        int y = session.World!.Y;
        int below = (y + 1) % 16;
        SetCell(session, 0, below, 0x80);
        _sidecarFile!.GetSidecar(session.World.ToPlayerRecord()).MarkEastWallSeen(DungeonMapKey, 0, y);

        // Act.
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, 16, y, unchecked((int)0xFFAAAAAA)).ShouldBeTrue();
        CellHas(session, 0, below, unchecked((int)0xFFAAAAAA)).ShouldBeFalse(); // the same cell seen from the west is a different sighting
    }

    [Fact]
    public void DungeonMap_InATower_PageUpGoesToTheHigherLevel()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        session.World!.Map.SetTile(20, 20, TowerTile);
        session.World.RefreshView();
        AddDungeon(4);
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Act.
        session.Press(BiosKeys.PageUp);

        // Assert.
        session.TextRow(0).ShouldStartWith("TOWER MAP   LEVEL 01");
    }

    [Fact]
    public void HelmMap_DrawExplored_DrawsOnlyTheExploredCells()
    {
        // Arrange.
        var video = new CgaVideo();
        var map = WorldMap.Empty;
        for (int i = 0; i < 64; i++)
        {
            map.SetTile((byte)i, (byte)i, 0x08);
        }

        // Act.
        HelmMap.DrawExplored(video, map, (x, _) => x < 32, null);

        // Assert.
        video.PixelAt(HelmMap.OverlayOriginX + (10 * 4) + 1, HelmMap.OverlayOriginY + (10 * 3)).ShouldBe(3);
        video.PixelAt(HelmMap.OverlayOriginX + (40 * 4) + 1, HelmMap.OverlayOriginY + (40 * 3)).ShouldBe(0);
    }
}
