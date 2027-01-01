using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.InteriorFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutOverworldFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class DrawViewTests : OutSessionTestsBase
{
    [Fact]
    public void DrawView_GivenARecordedView_ShouldBeUnchangedByReadingTheMaps()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();
        byte[] first = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        byte[] second = new byte[first.Length];

        // Act.
        session.DrawView(first);
        _ = session.DungeonMaps;
        session.DrawView(second);

        // Assert.
        second.ShouldBe(first);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void DrawView_GivenASecretDoorAndALadder_ShouldUsePerspectiveAndFacingSpecificStrokes()
    {
        // Arrange.
        var session = DungeonNavigationFixture.Start();
        session.EnterDungeon();
        _ = DungeonDataFixture.ClearMonsters(session);
        byte[] pixels = new byte[304 * 144];

        // Act. The entry ladder is drawn at depth 1 (origin 139): sprite 28 has rungs at y 39, 64, 94 and 124 from x
        // 140 to 180; sprite 29 is the edge-on line at x 160. The secret door east of the entry is a wall at inset 1
        // (y 44); once found, the door frame uses inset 2 (lintel y 62, jamb x 124).
        session.DrawView(pixels);
        byte alignedRung = DungeonNavigationFixture.Pixel(pixels, 170, 94);
        byte alignedEdge = DungeonNavigationFixture.Pixel(pixels, 160, 85);
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.DrawView(pixels);
        byte secretLintel = DungeonNavigationFixture.Pixel(pixels, 170, 62);
        byte secretWall = DungeonNavigationFixture.Pixel(pixels, 170, 44);
        byte sidewaysEdge = DungeonNavigationFixture.Pixel(pixels, 160, 85);
        byte oldRung = DungeonNavigationFixture.Pixel(pixels, 170, 94);
        session.NavigateDungeon(DungeonCommand.Search);
        session.DrawView(pixels);
        byte doorLintel = DungeonNavigationFixture.Pixel(pixels, 170, 62);
        byte doorJamb = DungeonNavigationFixture.Pixel(pixels, 124, 80);

        // Assert.
        alignedRung.ShouldBe((byte)15);
        alignedEdge.ShouldBe((byte)0);
        secretLintel.ShouldBe((byte)0);
        secretWall.ShouldBe((byte)15);
        sidewaysEdge.ShouldBe((byte)15);
        oldRung.ShouldBe((byte)0);
        doorLintel.ShouldBe((byte)15);
        doorJamb.ShouldBe((byte)15);
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, "CGATOWN.BIN", 816, 1, 3, 0)]
    [InlineData(VideoAdapter.Ega, "EGATOWN.BIN", 1632, 13, 15, 15)]
    [InlineData(VideoAdapter.Tandy, "T1KTOWN.BIN", 1632, 13, 14, 0)]
    public void DrawView_GivenTownTiles_ShouldRenderAdapterRowsAndTheLastTile(
        VideoAdapter adapter,
        string file,
        int size,
        byte lastTileColor,
        byte packedSample,
        byte rightEdge)
    {
        // Arrange.
        var requested = new List<(string Name, int Size)>();
        var session = InteriorFixture.Start(
            32,
            adapter,
            (name, count) =>
            {
                if (name == "TCD.BIN")
                {
                    return null;
                }

                requested.Add((name, count));
                return InteriorDataFixture.Tiles(adapter);
            });

        // Act.
        var entered = InteriorDataFixture.Enter(session);
        byte[] view = View(session);

        // Assert.
        entered.ShouldBeOfType<OutEnterResult.Entered>();
        requested.ShouldHaveSingleItem().ShouldBe((file, size));
        InteriorFixture.Pixel(view, 37, 17).ShouldBe(lastTileColor);
        view[143 * OutSession.ViewWidth + 296].ShouldBe((byte)(adapter == VideoAdapter.Cga ? 0 : 4));
        int sampleX = adapter switch { VideoAdapter.Cga => 299, VideoAdapter.Ega => 303, _ => 297 };
        view[136 * OutSession.ViewWidth + sampleX].ShouldBe(packedSample);
        view[^1].ShouldBe(rightEdge);
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, new byte[] { 0x60, 0, 0x30, 0 }, new byte[] { 1, 2, 0, 3 })]
    [InlineData(VideoAdapter.Tandy, new byte[] { 0x9a, 0, 0, 0, 0x07, 0xb0, 0, 0 }, new byte[] { 9, 10, 0, 7 })]
    [InlineData(VideoAdapter.Ega, new byte[] { 0x80, 0x40, 0x40, 0x40, 0, 0x40, 0xc0, 0 }, new byte[] { 9, 10, 0, 7 })]
    public void DrawView_GivenAdapterTileRows_ShouldDecodeBitOrderAndPlaneStride(VideoAdapter adapter, byte[] row, byte[] expected)
    {
        // Arrange.
        var tiles = new byte[52 * 16 * row.Length];
        row.CopyTo(tiles, 10 * 16 * row.Length + row.Length);
        var session = OutOverworldFixture.Start(tiles: tiles, adapter: adapter);
        int x = 9 * 16;
        int y = 4 * 16 + 1;

        // Act.
        var pixels = Render(session);
        var actual = new[] { OutOverworldFixture.Pixel(pixels, x, y), OutOverworldFixture.Pixel(pixels, x + 1, y), OutOverworldFixture.Pixel(pixels, x + 8, y), OutOverworldFixture.Pixel(pixels, x + 9, y) };

        // Assert.
        actual.ShouldBe(expected);
    }

    [Fact]
    public void DrawView_GivenPackedTerrainAtAWrappedViewEdge_ShouldSkipAnimationFrameIds()
    {
        // Arrange.
        var player = Player(x: 0, y: 0);
        var map = Grass();
        map[155 * 84 + 83] = 0x56;
        map[155 * 84] = 0x71;
        var session = OutOverworldFixture.Start(player, map);

        // Act.
        var pixels = Render(session);
        var actual = new[]
        {
            Cell(pixels, 7, 3), Cell(pixels, 8, 3), Cell(pixels, 9, 3), Cell(pixels, 10, 3), Cell(pixels, 9, 4)
        };

        // Assert.
        actual.ShouldBe(new byte[] { 6, 7, 9, 1, 10 });
    }

    [Fact]
    public void DrawView_GivenABlockedArrow_ShouldRotateWaterForKeyPollAndAfterCommand()
    {
        // Arrange.
        var tiles = EgaTiles();
        tiles[14 * 8] = 0x80;
        var session = OutOverworldFixture.Start(map: new byte[13104], tiles: tiles);
        byte first = OutOverworldFixture.Pixel(Render(session), 0, 0);

        // Act.
        session.Move(OutDirection.North);
        byte second = OutOverworldFixture.Pixel(Render(session), 0, 0);

        // Assert.
        first.ShouldBe((byte)0);
        second.ShouldBe((byte)1);
    }

    [Fact]
    public void DrawView_GivenABufferThatIsTooSmall_ShouldRejectTheIncompleteFrame()
    {
        // Arrange.
        var session = OutOverworldFixture.Start();

        // Act.
        var ex = Record.Exception(() => session.DrawView(new byte[304 * 144 - 1]));

        // Assert.
        ex.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("pixels");
    }
}
