namespace WorldDomination.Ultima.Two.DomainTests.Overworld.EraGateTests;

public sealed class TickTests
{
    [Fact]
    public void Tick_GivenAFreshRecord_ShouldWrapTheCountdownAndWaitTwoHundredFiftyFiveTurns()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var first = state.EndTurn();

        // Assert.
        first.ShouldBeNull();
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)0xff);
    }

    [Fact]
    public void Tick_GivenTheCountdownReachesZero_ShouldStampTheNextGatePositionAndReloadEight()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;

        // Act.
        var fault = state.EndTurn();

        // Assert: era 2, position 0 -> 2, which is the cell (0x30, 0x18); the old tile 0x08 stays remembered.
        fault.ShouldBeNull();
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)8);
        state.PlayerBytes[PlayerOffsets.GatePosition].ShouldBe((byte)2);
        state.Map.TileAt(0x30, 0x18).ShouldBe((byte)0xc0);
        state.PlayerBytes[PlayerOffsets.GateUnderTile].ShouldBe((byte)0x08);
    }

    [Fact]
    public void Tick_GivenTheGateMovesAgain_ShouldRestoreTheTileAtTheOldPosition()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;
        state.EndTurn();
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;

        // Act.
        state.EndTurn();

        // Assert: era 2, position 2 -> 4, the cell (0x2a, 0x18); the old cell shows the remembered tile again.
        state.Map.TileAt(0x30, 0x18).ShouldBe((byte)0x08);
        state.Map.TileAt(0x2a, 0x18).ShouldBe((byte)0xc0);
        state.PlayerBytes[PlayerOffsets.GatePosition].ShouldBe((byte)4);
    }

    [Fact]
    public void Tick_GivenTheNewCellIsNotAGroundTile_ShouldLeaveTheGateOut()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var bytes = fixture.AddMapSet(2, 0);
        bytes[(0x18 * 64) + 0x30] = 0x40;
        var state = fixture.Start();
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;
        state.PlayerBytes[PlayerOffsets.GateUnderTile] = 0x33;

        // Act.
        state.EndTurn();

        // Assert: the tile is 0x40, not below 0x14, so nothing is stamped and the remembered tile is unchanged.
        state.Map.TileAt(0x30, 0x18).ShouldBe((byte)0x40);
        state.PlayerBytes[PlayerOffsets.GateUnderTile].ShouldBe((byte)0x33);
        state.PlayerBytes[PlayerOffsets.GatePosition].ShouldBe((byte)2);
    }

    [Fact]
    public void Tick_GivenADestinationIsSet_ShouldDoNothing()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.Destination = 2;
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;

        // Act.
        state.EndTurn();

        // Assert.
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)1);
    }

    [Fact]
    public void Tick_GivenAPositionPastTheTable_ShouldReportInsteadOfReadingCode()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 1;
        state.PlayerBytes[PlayerOffsets.GatePosition] = 40;

        // Act.
        var fault = state.EndTurn();

        // Assert.
        fault.ShouldBe(new OverworldFault(OverworldFaultKind.GateOutOfRange, string.Empty));
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)0);
    }
}
