using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class DungeonNavigationTests
{
    [Fact]
    public void Next_SubtractiveRangeAndWrappedSeed_MatchExactDraws()
    {
        // Arrange.
        var rng = new DungeonRandom(0);
        var wrap = new DungeonRandom(0x6db8);

        // Act.
        int[] draws = [rng.Next(1, 4), rng.Next(1, 4), rng.Next(1, 255), rng.Next(10, 99), rng.Next(1, 16)];
        int[] wrapped = [wrap.Next(1, 16), wrap.Next(1, 400)];

        // Assert.
        draws.ShouldBe(new[] { 4, 3, 220, 99, 7 });
        wrapped.ShouldBe(new[] { 1, 78 });
        DungeonRandom.ContentsSeed(DateTimeOffset.UnixEpoch).ShouldBe((ushort)0x8dc);
    }

    [Fact]
    public void Generate_ObservedDosEntrySeed_MatchesAdjacentTerrain()
    {
        // Arrange. Only the observed inputs and terrain results come from the DOS run.
        // Act. Dungeon 49 is at (48,11) in the DS:18c8/191c table.
        var layout = new DungeonLevel(
            (48, 11),
            0,
            1,
            0x8dc);

        // Assert.
        layout[1, 1].ShouldBe(DungeonCell.LadderUp);
        layout[1, 2].ShouldBe(DungeonCell.Open);
        layout[2, 1].ShouldBe(DungeonCell.Door);
        layout[0, 1].ShouldBe(DungeonCell.Wall);
        layout[1, 0].ShouldBe(DungeonCell.Wall);
    }

    [Theory]
    [InlineData(DungeonCommand.TurnLeft, OutDirection.East, DungeonCommandResult.FaceLadder)]
    [InlineData(DungeonCommand.TurnRight, OutDirection.West, DungeonCommandResult.FaceLadder)]
    [InlineData(DungeonCommand.TurnAround, OutDirection.North, DungeonCommandResult.Exited)]
    public void NavigateDungeon_ObservedDosTurns_RequiresNorthSouthForExit(
        DungeonCommand turn,
        OutDirection facing,
        DungeonCommandResult climb)
    {
        // Arrange.
        var session = StartDosVector();

        // Act.
        session.EnterDungeon();
        uint enteredTurns = session.Turns;
        var entered = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        session.NavigateDungeon(turn);
        uint turnedTurns = session.Turns;
        var turned = session.DungeonFacing;
        var climbed = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        entered.ShouldBe((1, (1, 1), OutDirection.South));
        enteredTurns.ShouldBe(101u);
        turned.ShouldBe(facing);
        turnedTurns.ShouldBe(102u);
        climbed.ShouldBe(climb);
        session.Turns.ShouldBe(103u);
        session.Zone.ShouldBe(climb == DungeonCommandResult.Exited ? OutZone.Overworld : OutZone.Dungeon);
        session.Position.ShouldBe((48, 11));
    }

    [Fact]
    public void NavigateDungeon_ObservedDosWallToNorth_BlocksButTakesTurn()
    {
        // Arrange.
        var session = StartDosVector();
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.TurnAround);

        // Act.
        var step = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        step.ShouldBe(DungeonCommandResult.Blocked);
        session.DungeonPosition.ShouldBe((1, 1));
        session.DungeonFacing.ShouldBe(OutDirection.North);
        session.Turns.ShouldBe(103u);
    }

    [Fact]
    public void NavigateDungeon_Dos49SearchVector_RevealsDoorWithoutMoving()
    {
        // Arrange. The original observation pins terrain and command timing, not dungeon contents.
        var session = StartDosVector();
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.Forward);
        var before = (session.DungeonPosition, session.DungeonFacing, session.Turns);

        // Act.
        var found = session.NavigateDungeon(DungeonCommand.Search);

        // Assert.
        before.ShouldBe(((3, 2), OutDirection.East, 105u));
        found.ShouldBe(DungeonCommandResult.FoundDoor);
        session.DungeonPosition.ShouldBe((3, 2));
        session.DungeonFacing.ShouldBe(OutDirection.East);
        session.Turns.ShouldBe(106u);
    }

    [Theory]
    [InlineData(1, "11111111111 17008000001 12332321221 10000006001 13312322331 10000000001 13213113121 10000000001 13323331321 10000000001 11111111111")]
    [InlineData(2, "11111111111 10000000001 11321213131 10000007001 11323111221 10000000001 11121212121 10060000001 11332223211 10000080001 11111111111")]
    [InlineData(10, "11111111111 10000000101 13223833231 10100007101 11221123231 10000000001 13213221121 10000000001 11312113111 10100080001 11111111111")]
    public void Generate_RecordSeedAndDosBlockTables_MatchesColumnMajorTerrain(int floor, string columns)
    {
        // Arrange.
        byte[] expected = columns.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Select(code => (byte)(code - '0')).ToArray();

        // Act.
        var layout = new DungeonLevel(
            (0, 1),
            PlayerRecordFixture.Seed,
            floor,
            0x8dc);
        byte[] terrain = new byte[121];
        byte[] items = new byte[121];
        for (int i = 0; i < 121; i++)
        {
            terrain[i] = (byte)layout[i / 11, i % 11];
            items[i] = (byte)layout.ItemAt(i / 11, i % 11);
        }

        // Assert.
        terrain.ShouldBe(expected);
        if (floor == 1)
        {
            items[14].ShouldBe((byte)5);
            items[104].ShouldBe((byte)5);
            items.Count(item => item != 0).ShouldBe(2);
        }
    }

    [Fact]
    public void NavigateDungeon_SearchAndRoundTrip_RegeneratesFloorAndChargesEachCommand()
    {
        // Arrange. The monsters of the first floor are removed so that they cannot stand on the route.
        var session = Start(
            record: null,
            DungeonDataFixture.ClockAt(130));

        // Act.
        var entered = session.EnterDungeon();
        _ = DungeonDataFixture.ClearMonsters(session);
        var initial = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        var noSearch = session.NavigateDungeon(DungeonCommand.Search);
        var left = session.NavigateDungeon(DungeonCommand.TurnLeft);
        var needsFacing = session.NavigateDungeon(DungeonCommand.Climb);
        var blocked = session.NavigateDungeon(DungeonCommand.Forward);
        var found = session.NavigateDungeon(DungeonCommand.Search);
        var moved = session.NavigateDungeon(DungeonCommand.Forward);
        var noLadder = session.NavigateDungeon(DungeonCommand.Climb);
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.TurnRight);
        for (int i = 0; i < 6; i++)
        {
            session.NavigateDungeon(DungeonCommand.Forward);
        }

        var down = session.NavigateDungeon(DungeonCommand.Climb);
        var next = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        var up = session.NavigateDungeon(DungeonCommand.Climb);
        var returned = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        _ = DungeonDataFixture.ClearMonsters(session); // The regenerated floor brings new monsters.
        var about = session.NavigateDungeon(DungeonCommand.TurnAround);
        for (int i = 0; i < 6; i++)
        {
            session.NavigateDungeon(DungeonCommand.Forward);
        }

        session.NavigateDungeon(DungeonCommand.TurnLeft);
        var blockedAgain = session.NavigateDungeon(DungeonCommand.Forward);
        var pass = session.NavigateDungeon(DungeonCommand.Pass);

        // Assert.
        entered.ShouldBe(new DungeonEnterResult.Entered("The Unholy Hole"));
        initial.ShouldBe((1, (1, 1), OutDirection.South));
        noSearch.ShouldBe(DungeonCommandResult.FoundNothing);
        left.ShouldBe(DungeonCommandResult.Turned);
        needsFacing.ShouldBe(DungeonCommandResult.FaceLadder);
        blocked.ShouldBe(DungeonCommandResult.Blocked);
        found.ShouldBe(DungeonCommandResult.FoundDoor);
        moved.ShouldBe(DungeonCommandResult.Moved);
        noLadder.ShouldBe(DungeonCommandResult.NoLadder);
        down.ShouldBe(DungeonCommandResult.Descended);
        next.ShouldBe((2, (3, 7), OutDirection.South));
        up.ShouldBe(DungeonCommandResult.Ascended);
        returned.ShouldBe((1, (3, 7), OutDirection.South));
        about.ShouldBe(DungeonCommandResult.Turned);
        blockedAgain.ShouldBe(DungeonCommandResult.Blocked);
        pass.ShouldBe(DungeonCommandResult.Passed);
        session.DungeonFacing.ShouldBe(OutDirection.West);
        session.DungeonPosition.ShouldBe((3, 1));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 28);
        session.Food.ShouldBe(PlayerRecordFixture.Food);
    }

    [Fact]
    public void DrawView_SecretDoorAndLadder_UsesPerspectiveAndFacingSpecificStrokes()
    {
        // Arrange.
        var session = Start();
        session.EnterDungeon();
        _ = DungeonDataFixture.ClearMonsters(session);
        byte[] pixels = new byte[304 * 144];

        // Act. The entry ladder is drawn at depth 1 (origin 139): sprite 28 has rungs at y 39, 64, 94 and 124 from x
        // 140 to 180; sprite 29 is the edge-on line at x 160. The secret door east of the entry is a wall at inset 1
        // (y 44); once found, the door frame uses inset 2 (lintel y 62, jamb x 124).
        session.DrawView(pixels);
        byte alignedRung = Pixel(pixels, 170, 94);
        byte alignedEdge = Pixel(pixels, 160, 85);
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.DrawView(pixels);
        byte secretLintel = Pixel(pixels, 170, 62);
        byte secretWall = Pixel(pixels, 170, 44);
        byte sidewaysEdge = Pixel(pixels, 160, 85);
        byte oldRung = Pixel(pixels, 170, 94);
        session.NavigateDungeon(DungeonCommand.Search);
        session.DrawView(pixels);
        byte doorLintel = Pixel(pixels, 170, 62);
        byte doorJamb = Pixel(pixels, 124, 80);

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

    [Fact]
    public void DrawView_CoffinFiveCellsAhead_ClampsOriginAndShift()
    {
        // Arrange. A clear corridor south of the entry with only a coffin at (1,6), five cells ahead.
        var run = new DungeonRun(
            (0, 1),
            PlayerRecordFixture.Seed,
            DungeonDataFixture.Clock);
        for (int y = 2; y <= 6; y++)
        {
            run.Grid[1, y] = DungeonCell.Open;
            run.Grid.SetMonster((1, y), DungeonLevel.Empty);
            run.Grid.SetItem((1, y), y == 6 ? DungeonLevel.Coffin : 0);
        }

        byte[] pixels = new byte[304 * 144];
        var view = new DungeonView(pixels, VideoAdapter.Ega);

        // Act.
        view.Draw(run);

        // Assert. ac91 caps the origin index at four (DS:24bc origin 84) with shift five, so the coffin's first
        // stroke from (-50,5) to (50,5) lands on y 84 from x 158 to 161.
        Pixel(pixels, 160, 84).ShouldBe((byte)15);
        Pixel(pixels, 160, 85).ShouldBe((byte)0);
    }

    [Theory]
    [InlineData((byte)DungeonCell.Open, 15)]
    [InlineData((byte)DungeonCell.Door, 0)]
    public void DrawView_VisibleMonsterAtDepthOne_DrawsBehindItUnlessOnDoor(byte terrain, int expectedInk)
    {
        // Arrange.
        const int ranger = 0;
        var run = new DungeonRun(
            (0, 1),
            PlayerRecordFixture.Seed,
            DungeonDataFixture.Clock);
        run.Grid[1, 2] = (DungeonCell)terrain;
        run.Grid[2, 2] = DungeonCell.Open;
        run.Grid.SetMonster((1, 2), ranger);
        byte[] pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        var view = new DungeonView(pixels, VideoAdapter.Ega);

        // Act.
        view.Draw(run);

        // Assert. The depth-two open left side runs from inset 1 to inset 2 (screen x 88 to 124) at y 62, viewport y 54.
        pixels[54 * OutSession.ViewWidth + 98].ShouldBe((byte)expectedInk);
    }

    private static byte Pixel(byte[] pixels, int x, int y) => pixels[(y - 8) * 304 + x - 8];

    private static OutSession StartDosVector()
    {
        byte[] record = PlayerRecordFixture.Create();
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x32), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x34), 48);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x36), 11);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xb8), 48);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xba), 11);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xac), 100);
        return Start(record);
    }

    // The player stands on dungeon 49 at (48,11) unless the record says otherwise.
    private static OutSession Start(
        byte[]? record = null,
        TimeProvider? clock = null) => OutSession.Start(
        new OutHandoff(VideoAdapter.Ega, 2),
        (file, _) => file switch
        {
            "PLAYER2.U1" => record ?? InteriorDataFixture.Player(48, 11),
            _ => DungeonDataFixture.ReadAsset(file)
        },
        clock ?? DungeonDataFixture.Clock);
}
