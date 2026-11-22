using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class InteriorTests
{
    [Theory]
    [InlineData(32, 9, 83, 77)]
    [InlineData(9, 2, 71, 80)]
    public void Move_TownLayout_UsesLocalCollisionAndLeavesWorldCoordinateUntouched(
        int location,
        int layout,
        byte x,
        byte y)
    {
        // Arrange.
        var session = Start(
            location,
            layout,
            x,
            y);

        // Act.
        var entered = session.Enter();
        var spawn = session.InteriorPosition;
        byte[] initial = View(session);
        var nested = session.Enter();
        var npc = session.Move(OutDirection.East);
        var hidden = session.Move(OutDirection.North);
        byte[] moved = View(session);
        var marker = session.Move(OutDirection.North);
        var markerPosition = session.InteriorPosition;
        var wall = session.Move(OutDirection.West);
        var northWall = session.Move(OutDirection.North);
        var south = session.Move(OutDirection.South);
        var spawnWall = session.Move(OutDirection.South);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(OutZone.Town, "QA Interior"));
        spawn.ShouldBe((19, 17));
        Pixel(initial, 37, 17).ShouldBe((byte)((20 + layout) & 15));
        Pixel(initial, 19, 17).ShouldBe((byte)2);
        Pixel(initial, 20, 17).ShouldBe((byte)1);
        Pixel(initial, 19, 16).ShouldBe((byte)1);
        nested.ShouldBeOfType<OutEnterResult.NothingToEnter>();
        npc.ShouldBe(OutMoveResult.InteriorBlocked);
        wall.ShouldBe(OutMoveResult.InteriorBlocked);
        hidden.ShouldBe(OutMoveResult.Moved);
        Pixel(moved, 19, 17).ShouldBe((byte)1);
        Pixel(moved, 19, 16).ShouldBe((byte)2);
        marker.ShouldBe(OutMoveResult.Moved);
        markerPosition.ShouldBe((19, 15));
        south.ShouldBe(OutMoveResult.Moved);
        spawnWall.ShouldBe(OutMoveResult.InteriorBlocked);
        northWall.ShouldBe(OutMoveResult.InteriorBlocked);
        session.Position.ShouldBe(((int)x, (int)y));
        session.Zone.ShouldBe(OutZone.Town);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 9);
    }

    [Theory]
    [InlineData(32, 9, 83, 77, OutZone.Town)]
    [InlineData(33, 0, 125, 122, OutZone.Castle)]
    [InlineData(40, 1, 164, 143, OutZone.Castle)]
    public void Enter_ExitAndReentry_RecreatesLocalVisitAndPreservesOverworldRecord(
        int location,
        int layout,
        byte x,
        byte y,
        OutZone zone)
    {
        // Arrange.
        var session = Start(
            location,
            layout,
            x,
            y);
        var before = session.CaptureTransfer().Record.Bytes.ToArray();
        byte[] expected = (byte[])before.Clone();
        bool castle = zone == OutZone.Castle;
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(0xac), PlayerRecordFixture.Turns + (castle ? 4u : 5u));

        // Act.
        var entered = session.Enter();
        var spawn = session.InteriorPosition;
        byte[] first = View(session);
        var north = session.Move(OutDirection.North);
        var step = session.Move(castle ? OutDirection.North : OutDirection.West);
        var approach = castle ? step : session.Move(OutDirection.South);
        var exit = session.Move(castle ? OutDirection.West : OutDirection.South);
        var restored = session.Position;
        var localAfterExit = session.InteriorPosition;
        var zoneAfterExit = session.Zone;
        var after = session.CaptureTransfer().Record.Bytes.ToArray();
        var reentered = session.Enter();
        byte[] second = View(session);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(zone, "QA Interior"));
        north.ShouldBe(OutMoveResult.Moved);
        step.ShouldBe(OutMoveResult.Moved);
        approach.ShouldBe(OutMoveResult.Moved);
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        restored.ShouldBe(((int)x, (int)y));
        localAfterExit.ShouldBeNull();
        zoneAfterExit.ShouldBe(OutZone.Overworld);
        after.ShouldBe(expected);
        reentered.ShouldBe(entered);
        session.InteriorPosition.ShouldBe(spawn);
        second.ShouldBe(first);
        if (castle)
        {
            spawn.ShouldBe((0, 9));
            Pixel(first, 1, 9).ShouldBe((byte)1);
            int doorY = layout == 0 ? 14 : 4;
            Pixel(first, 31, doorY).ShouldBe((byte)11);
            Pixel(first, 35, doorY).ShouldBe((byte)11);
        }
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, "CGATOWN.BIN", 816, 1, 3, 0)]
    [InlineData(VideoAdapter.Ega, "EGATOWN.BIN", 1632, 13, 15, 15)]
    [InlineData(VideoAdapter.Tandy, "T1KTOWN.BIN", 1632, 13, 14, 0)]
    public void DrawView_TownTiles_RenderAdapterRowsAndLastTile(
        VideoAdapter adapter,
        string file,
        int size,
        byte lastTileColor,
        byte packedSample,
        byte rightEdge)
    {
        // Arrange.
        var requested = new List<(string Name, int Size)>();
        var session = Start(
            32,
            9,
            83,
            77,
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
        var entered = session.Enter();
        byte[] view = View(session);

        // Assert.
        entered.ShouldBeOfType<OutEnterResult.Entered>();
        requested.ShouldHaveSingleItem().ShouldBe((file, size));
        Pixel(view, 37, 17).ShouldBe(lastTileColor);
        view[143 * OutSession.ViewWidth + 296].ShouldBe((byte)(adapter == VideoAdapter.Cga ? 0 : 4));
        int sampleX = adapter switch { VideoAdapter.Cga => 299, VideoAdapter.Ega => 303, _ => 297 };
        view[136 * OutSession.ViewWidth + sampleX].ShouldBe(packedSample);
        view[^1].ShouldBe(rightEdge);
    }

    [Theory]
    [InlineData("TCD.BIN", false, "TCD.BIN: expected at least 6840 bytes.")]
    [InlineData("EGATOWN.BIN", false, "EGATOWN.BIN: expected at least 1632 bytes.")]
    [InlineData("EGATOWN.BIN", true, "Missing synthetic file.")]
    public void Enter_UnavailableInteriorAsset_LeavesOutdoorsAndTakesOneTurn(
        string badFile,
        bool missing,
        string message)
    {
        // Arrange.
        var session = Start(
            33,
            0,
            125,
            122,
            overrideAsset: (file, size) => file != badFile ? null
                : missing ? throw new FileNotFoundException(message) : new byte[size - 1]);

        // Act.
        var result = session.Enter();

        // Assert.
        result.ShouldBe(new OutEnterResult.Unavailable(message));
        session.Zone.ShouldBe(OutZone.Overworld);
        session.InteriorPosition.ShouldBeNull();
        session.Position.ShouldBe((125, 122));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void Enter_PaddedInteriorAssets_UsesLayoutAndTilePrefixes()
    {
        // Arrange.
        var session = Start(32, 9, 83, 77, overrideAsset: (file, _) => file == "TCD.BIN"
            ? [.. InteriorDataFixture.Layouts(), 255]
            : [.. InteriorDataFixture.Tiles(VideoAdapter.Ega), 255]);

        // Act.
        var entered = session.Enter();
        var initial = View(session);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(OutZone.Town, "QA Interior"));
        Pixel(initial, 37, 17).ShouldBe((byte)13);
    }

    [Theory]
    [InlineData(41, OutZone.Overworld)]
    [InlineData(49, OutZone.Dungeon)]
    public void Enter_NonTownOrCastle_UsesExistingLocationDispatch(int location, OutZone expected)
    {
        // Arrange.
        var requested = new List<string>();
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) =>
            {
                requested.Add(file);
                return file switch
                {
                    "PLAYER2.U1" => PlayerRecordFixture.Create(),
                    "OUT.EXE" => LocationExecutable(location),
                    _ => DungeonDataFixture.ReadAsset(file)
                };
            },
            DungeonDataFixture.Clock);

        // Act.
        var result = session.Enter();

        // Assert.
        session.Zone.ShouldBe(expected);
        if (expected == OutZone.Dungeon)
        {
            result.ShouldBe(new OutEnterResult.Entered(OutZone.Dungeon, "QA Cellar"));
            session.DungeonFloor.ShouldBe(1);
        }
        else
        {
            result.ShouldBe(new OutEnterResult.Landmark("QA Cellar"));
            session.IsInteracting.ShouldBeTrue();
            session.Interact(' ').ShouldBeTrue();
        }

        requested.ShouldBe(new[] { "PLAYER2.U1", "EGATILES.BIN", "MAP.BIN", "OUT.EXE" });
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    private static byte[] LocationExecutable(int location)
    {
        byte[] bytes = DungeonDataFixture.Create(location);
        // Synthetic landmark 0 uses the fixture name and a strength bonus.
        if (location == 41)
        {
            bytes.AsSpan(0xd680 + 0x307c + 2 * 49, 2).CopyTo(bytes.AsSpan(0xd680 + 0x307c + 2 * location));
            bytes[0xd680 + 0x3708] = 1;
        }

        return bytes;
    }

    private static OutSession Start(
        int location,
        int layout,
        byte x,
        byte y,
        VideoAdapter adapter = VideoAdapter.Ega,
        Func<string, int, byte[]?>? overrideAsset = null) => OutSession.Start(
        new OutHandoff(adapter, 2),
        (file, size) => file switch
        {
            "PLAYER2.U1" => InteriorDataFixture.Player(x, y),
            "OUT.EXE" => InteriorDataFixture.Executable(
                location,
                x,
                y,
                layout),
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => overrideAsset?.Invoke(file, size) ?? InteriorDataFixture.Layouts(),
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(adapter),
            _ => overrideAsset?.Invoke(file, size) ?? InteriorDataFixture.Tiles(adapter)
        });

    private static byte[] View(OutSession session)
    {
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(view);
        return view;
    }

    private static byte Pixel(
        byte[] view,
        int x,
        int y) => view[y * 8 * OutSession.ViewWidth + x * 8];
}
