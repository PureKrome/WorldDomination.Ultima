using static WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests.EraGateFixture;
using static WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests.StepFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class StepTests
{
    [Fact]
    public void Step_GivenTheGate_ShouldCarryThePlayerToTheNextEraGateCell()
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
    public void Step_GivenTheGate_ShouldSaveTheOldEraWithTheTileUnderTheGateRestored()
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
    public void Step_GivenTheGateFromTheLowestEra_ShouldGoToEraOne()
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
    public void Step_GivenTheGateAndTheNewEraFileIsGone_ShouldFaultBeforeAnythingChanges()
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
    public void Step_GivenTheGateAndThePlayerFileIsGone_ShouldFaultAndPutTheGateBack()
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
    public void Step_GivenTheGateAndAnImpossiblePosition_ShouldFault()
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
    public void Step_GivenTheGateAndADestinationIsSet_ShouldStillMoveButWriteNothing()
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

    [Theory]
    [InlineData(Direction.North, 20, 19)]
    [InlineData(Direction.South, 20, 21)]
    [InlineData(Direction.East, 21, 20)]
    [InlineData(Direction.West, 19, 20)]
    public void Step_GivenOpenGround_ShouldMoveOneCellAndFlipTheToggle(Direction direction, int x, int y)
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var result = state.Step(direction);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Moved);
        state.X.ShouldBe((byte)x);
        state.Y.ShouldBe((byte)y);
        state.StepToggle.ShouldBe((byte)0xff);
        result.Effects.ShouldBe(StepEffects.FootstepSound);
    }

    [Theory]
    [InlineData(Direction.North, 0x00)]
    [InlineData(Direction.South, 0x00)]
    [InlineData(Direction.East, 0x08)]
    [InlineData(Direction.West, 0x08)]
    public void Step_GivenWaterOrMountains_ShouldRefuseAndUndoTheStep(Direction direction, int view)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var bytes = fixture.AddMapSet(2, 0);
        int cell = direction switch
        {
            Direction.North => (19 * 64) + 20,
            Direction.South => (21 * 64) + 20,
            Direction.East => (20 * 64) + 21,
            _ => (20 * 64) + 19
        };
        bytes[cell] = TileFor(view);
        var state = fixture.Start();

        // Act.
        var result = state.Step(direction);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Blocked);
        state.X.ShouldBe((byte)20);
        state.Y.ShouldBe((byte)20);
        state.StepToggle.ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x14, true)]
    [InlineData(0x16, false)]
    [InlineData(0x20, false)]
    [InlineData(0x22, true)]
    [InlineData(0x2a, true)]
    [InlineData(0x2c, true)]
    [InlineData(0x38, true)]
    [InlineData(0x3a, false)]
    public void Step_GivenOnFoot_ShouldFollowThePassageTable(int view, bool passes)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, view);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(passes ? StepOutcome.Moved : StepOutcome.Blocked);
    }

    [Fact]
    public void Step_GivenOnFoot_ShouldCostNineteenHundredthsOfFood()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        state.Step(Direction.North);

        // Assert.
        state.PlayerBytes[PlayerOffsets.Food..(PlayerOffsets.Food + 3)].ShouldBe([0x03, 0x99, 0x81]);
    }

    [Fact]
    public void Step_GivenBlockedOnFoot_ShouldStillCostFood()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x08);

        // Act.
        state.Step(Direction.North);

        // Assert: the food is spent before the tile is looked at (2596-25bd come before 25c0).
        state.PlayerBytes[PlayerOffsets.Food].ShouldBe((byte)0x03);
    }

    [Theory]
    [InlineData((byte)0, StepEffects.FootstepSound)] // On foot the walk sounds before it charges (2575-25bd).
    [InlineData((byte)0x22, StepEffects.HorseFootstepOnly)] // The horse's 2557 comes before the first charge (2627-264b).
    [InlineData((byte)0x26, StepEffects.None)] // The plane charges before any sound.
    public void Step_GivenStarvingAtTheFirstCharge_ShouldSayWhichStepsHadSounded(byte avatar, StepEffects expected)
    {
        // Arrange: no food at all.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 4, avatar);
        state.PlayerBytes.AsSpan(PlayerOffsets.Food, 3).Clear();

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Died);
        result.Effects.ShouldBe(expected);
    }

    [Fact]
    public void Step_GivenFoodRunsOut_ShouldKillThePlayerAndClearTheRecord()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.PlayerBytes[PlayerOffsets.Food] = 0;
        state.PlayerBytes[PlayerOffsets.Food + 2] = 0x10;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Died);
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0);
        state.PlayerBytes[PlayerOffsets.Food + 2].ShouldBe((byte)0);
    }

    [Fact]
    public void Step_GivenAMarshTile_ShouldCostFiveHitPointsAndStillPass()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x02);
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0x04;
        state.PlayerBytes[PlayerOffsets.HitPoints + 1] = 0x00;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Moved);
        result.Effects.HasFlag(StepEffects.TileDamage).ShouldBeTrue();
        state.PlayerBytes[PlayerOffsets.HitPoints..(PlayerOffsets.HitPoints + 2)].ShouldBe([0x03, 0x95]);
    }

    [Fact]
    public void Step_GivenAMarshTileWithTooFewHitPoints_ShouldDie()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x02);
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0x00;
        state.PlayerBytes[PlayerOffsets.HitPoints + 1] = 0x03;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Died);
        state.PlayerBytes[PlayerOffsets.HitPoints + 1].ShouldBe((byte)0);
    }

    [Fact]
    public void Step_GivenARingFieldAndTheRing_ShouldPassWithoutHurt()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x2e);
        state.PlayerBytes[PlayerOffsets.Ring] = 1;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Moved);
        result.Effects.HasFlag(StepEffects.RingFieldCrossed).ShouldBeTrue();
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Step_GivenARingFieldWithoutTheRingAndEnoughHitPoints_ShouldLoseTenHundred()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x2e);
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0x25;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Moved);
        result.Effects.HasFlag(StepEffects.RingFieldBurned).ShouldBeTrue();
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x15);
    }

    [Fact]
    public void Step_GivenARingFieldWithoutTheRingAndTooFewHitPoints_ShouldDie()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x2e);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Died);
    }

    [Fact]
    public void Step_GivenTheMovementTimerIsRunning_ShouldRefuseEveryStep()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.MovementBlockTimer = 3;

        // Act.
        var result = state.Step(Direction.East);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Blocked);
        result.Effects.HasFlag(StepEffects.MovementTimerBlocked).ShouldBeTrue();
        state.X.ShouldBe((byte)20);
    }

    [Fact]
    public void Step_GivenARocket_ShouldNeverMove()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x04, 0x28);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Blocked);
        result.Effects.ShouldBe(StepEffects.None);
    }

    [Theory]
    [InlineData(0x00, true)]
    [InlineData(0x04, false)]
    public void Step_GivenAShip_ShouldSailOnWaterOnlyAndEatNoFood(int view, bool passes)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, view, 0x24);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(passes ? StepOutcome.Moved : StepOutcome.Blocked);
        result.Effects.ShouldBe(StepEffects.None);
        state.PlayerBytes[PlayerOffsets.Food].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Step_GivenAShipIntoMarsh_ShouldStillTakeTheTileDamageBeforeBeingRefused()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x02, 0x24);

        // Act.
        var result = state.Step(Direction.North);

        // Assert: the tile effects (248b) come before the avatar rules (2520).
        result.Outcome.ShouldBe(StepOutcome.Blocked);
        result.Effects.ShouldBe(StepEffects.TileDamage);
    }

    [Theory]
    [InlineData(0x04, true)]
    [InlineData(0x02, false)]
    [InlineData(0x06, false)]
    [InlineData(0x08, false)]
    [InlineData(0x16, false)]
    public void Step_GivenAPlane_ShouldUseTheFootRulesPlusTwoMoreRefusals(int view, bool passes)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, view, 0x26);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(passes ? StepOutcome.Moved : StepOutcome.Blocked);
    }

    [Fact]
    public void Step_GivenAPlane_ShouldSpendFoodTwice()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x04, 0x26);

        // Act.
        state.Step(Direction.North);

        // Assert: 0x19 twice: 4.00.00 - 0.00.38 = 3.99.62.
        state.PlayerBytes[PlayerOffsets.Food..(PlayerOffsets.Food + 3)].ShouldBe([0x03, 0x99, 0x62]);
    }

    [Fact]
    public void Step_GivenAvatar22_ShouldRefuseMarshButOtherwiseWalk()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x02, 0x22);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Blocked);
    }

    [Fact]
    public void Step_GivenAvatar22OnGrass_ShouldWalkAndSpendFoodTwice()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x04, 0x22);

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Moved);
        state.PlayerBytes[PlayerOffsets.Food + 2].ShouldBe((byte)0x62);
    }

    [Fact]
    public void Step_GivenAPlaneRunsOutOfFood_ShouldDie()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartWithNorth(fixture, 0x04, 0x26);
        state.PlayerBytes[PlayerOffsets.Food] = 0;
        state.PlayerBytes[PlayerOffsets.Food + 2] = 0x20;

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Died);
    }

    [Fact]
    public void Step_GivenTheWorldMapEdge_ShouldWrapThePositionToTheOtherSide()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 0, y: 0);

        // Act.
        state.RefreshView();
        var west = state.Step(Direction.West);
        state.RefreshView();
        var north = state.Step(Direction.North);

        // Assert.
        west.Outcome.ShouldBe(StepOutcome.Moved);
        north.Outcome.ShouldBe(StepOutcome.Moved);
        state.X.ShouldBe((byte)63);
        state.Y.ShouldBe((byte)63);
    }

    [Fact]
    public void Step_GivenOffTheEdgeOfATown_ShouldReturnToTheSavedWorldPosition()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 2, 0, 30);
        state.PlayerBytes[PlayerOffsets.SavedX] = 40;
        state.PlayerBytes[PlayerOffsets.SavedY] = 41;

        // Act.
        var result = state.Step(Direction.West);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.LeftSubMap);
        state.MapNumber.ShouldBe((byte)0);
        state.X.ShouldBe((byte)40);
        state.Y.ShouldBe((byte)41);
        state.StepToggle.ShouldBe((byte)0);
        fixture.Store.Files["PLAYER"][PlayerOffsets.Map].ShouldBe((byte)0);
    }

    [Fact]
    public void Step_GivenLeavingWithADestination_ShouldStampTheRocketAndWriteNothing()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 1, 0, 30);
        state.Destination = 3;
        state.PlayerBytes[PlayerOffsets.RocketX] = 9;
        state.PlayerBytes[PlayerOffsets.RocketY] = 8;
        byte[] playerBefore = [.. fixture.Store.Files["PLAYER"]];

        // Act.
        var result = state.Step(Direction.West);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.LeftSubMap);
        state.Map.TileAt(9, 8).ShouldBe((byte)0x50);
        fixture.Store.Files["PLAYER"].ShouldBe(playerBefore);
    }

    [Fact]
    public void Step_GivenLeavingWithTheRocketOutsideTheMap_ShouldFaultAndRestoreTheSubMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 1, 0, 30);
        state.Destination = 3;
        state.PlayerBytes[PlayerOffsets.RocketY] = 200;

        // Act.
        var result = state.Step(Direction.West);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.PositionOutOfMap, string.Empty));
        state.MapNumber.ShouldBe((byte)1);
    }

    [Fact]
    public void Step_GivenLeavingAndTheWorldMapFileIsGone_ShouldFaultAndKeepThePlayerInside()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 1, 0, 30);
        fixture.Store.Remove("MAPX20");

        // Act.
        var result = state.Step(Direction.West);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "MAPX20"));
        state.MapNumber.ShouldBe((byte)1);
        state.X.ShouldBe((byte)0);
    }

    [Fact]
    public void Step_GivenLeavingAndThePlayerFileIsGone_ShouldFaultAndRestoreTheSubMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 1, 0, 30);
        fixture.Store.Remove("PLAYER");

        // Act.
        var result = state.Step(Direction.West);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnwritable, "PLAYER"));
        state.MapNumber.ShouldBe((byte)1);
    }

    [Fact]
    public void Step_GivenInsideATownWithRoom_ShouldUseTheSameTileRules()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartInSubMap(fixture, 2, 31, 30);
        state.Map.SetTile(31, 29, TileFor(0x08));
        state.RefreshView();

        // Act.
        var result = state.Step(Direction.North);

        // Assert.
        result.Outcome.ShouldBe(StepOutcome.Blocked);
        state.Y.ShouldBe((byte)30);
    }
}
