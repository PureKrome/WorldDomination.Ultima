using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class EraGateTests
{
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(2, 0, 2)]
    [InlineData(2, 1, 2)]
    [InlineData(2, 2, 1)]
    [InlineData(6, 4, 3)]
    [InlineData(6, 2, 4)]
    [InlineData(4, 1, 3)]
    [InlineData(4, 3, 2)]
    public void DestinationEra_PositionAndEra_NeverReturnsTheCurrentEra(int position, int era, int expected)
    {
        // Arrange and act.
        byte target = EraGate.DestinationEra((byte)position, (byte)era);

        // Assert.
        target.ShouldBe((byte)expected);
        target.ShouldNotBe((byte)era);
    }

    [Fact]
    public void Tick_FreshRecord_WrapsTheCountdownAndWaitsTwoHundredFiftyFiveTurns()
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
    public void Tick_CountdownReachesZero_StampsTheNextGatePositionAndReloadsEight()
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
    public void Tick_GateMovesAgain_RestoresTheTileAtTheOldPosition()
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
    public void Tick_NewCellIsNotGroundTile_LeavesTheGateOut()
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
    public void Tick_DestinationSet_DoesNothing()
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
    public void Tick_PositionPastTheTable_ReportsInsteadOfReadingCode()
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

    private static OverworldState StartOnGate(WorldFixture fixture, byte era, byte position)
    {
        var bytes = fixture.AddMapSet(era, 0);
        byte newEra = EraGate.DestinationEra(position, era);
        fixture.AddMapSet(newEra, 0, 0x04);
        fixture.Player[PlayerOffsets.GatePosition] = position;
        bytes[(19 * 64) + 20] = EraGate.GateTile;
        return fixture.Start(era: era);
    }

    [Fact]
    public void Step_OntoTheGate_CarriesThePlayerToTheNextEraGateCell()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        state.PlayerBytes[PlayerOffsets.GateUnderTile] = 0x08;

        // Act.
        var result = state.Step(Direction.North);

        // Assert: era 2 with position 0 leads to era 0; the arrival cell is the era-0 table row for position 0.
        result.Outcome.ShouldBe(StepOutcome.SteppedThroughEraGate);
        state.Era.ShouldBe((byte)0);
        result.Effects.HasFlag(StepEffects.EraGateSound).ShouldBeTrue();
        EraGateTable.TryGet(0, 0, out byte x, out byte y).ShouldBeTrue();
        state.X.ShouldBe(x);
        state.Y.ShouldBe(y);
        state.Map.TileAt(20, 19).ShouldBe((byte)0x04);
    }

    [Fact]
    public void Step_OntoTheGate_SavesTheOldEraWithTheTileUnderTheGateRestored()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        state.PlayerBytes[PlayerOffsets.GateUnderTile] = 0x08;

        // Act.
        state.Step(Direction.North);

        // Assert: the cell the player stepped onto is saved with the remembered tile, not the gate.
        fixture.Store.Files["MAPX20"][(19 * 64) + 20].ShouldBe((byte)0x08);
        fixture.Store.Files["PLAYER"][PlayerOffsets.Era].ShouldBe((byte)2);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedY].ShouldBe((byte)19);
    }

    [Fact]
    public void Step_OntoTheGateFromTheLowestEra_GoesToEraOne()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 0, 0);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.SteppedThroughEraGate);
        state.Era.ShouldBe((byte)1);
    }

    [Fact]
    public void Step_OntoTheGateWithTheNewEraFileGone_FaultsBeforeAnythingChanges()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        fixture.Store.Remove("MAPX00");
        byte[] playerBefore = [.. fixture.Store.Files["PLAYER"]];

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "MAPX00"));
        state.Era.ShouldBe((byte)2);
        state.Y.ShouldBe((byte)20);
        fixture.Store.Files["PLAYER"].ShouldBe(playerBefore);
    }

    [Fact]
    public void Step_OntoTheGateWithThePlayerFileGone_FaultsAndPutsTheGateBack()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        fixture.Store.Remove("PLAYER");

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Faulted);
        state.Era.ShouldBe((byte)2);
        state.Map.TileAt(20, 19).ShouldBe(EraGate.GateTile);
    }

    [Fact]
    public void Step_OntoTheGateWithAnImpossiblePosition_Faults()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        state.PlayerBytes[PlayerOffsets.GatePosition] = 40;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.GateOutOfRange, string.Empty));
    }

    [Fact]
    public void Step_OntoTheGateWhileADestinationIsSet_StillMovesButWritesNothing()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnGate(fixture, 2, 0);
        state.Destination = 3;
        byte[] playerBefore = [.. fixture.Store.Files["PLAYER"]];

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.SteppedThroughEraGate);
        fixture.Store.Files["PLAYER"].ShouldBe(playerBefore);
    }
}
