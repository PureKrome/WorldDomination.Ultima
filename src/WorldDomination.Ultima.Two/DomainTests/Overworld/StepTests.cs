using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class StepTests
{
    // A tile byte whose view value is the given even value: (tile >> 1) and 0xfe.
    private static byte TileFor(int view) => (byte)(view * 2);

    private static OverworldState StartWithNorth(WorldFixture fixture, int northView, byte avatarOverride = 0)
    {
        var bytes = fixture.AddMapSet(2, 0);
        bytes[(19 * 64) + 20] = TileFor(northView);
        var state = fixture.Start();
        if (avatarOverride != 0)
        {
            state.AvatarTile = avatarOverride;
            state.RefreshView();
        }

        return state;
    }

    private static OverworldState StartInSubMap(WorldFixture fixture, byte subMap, byte x, byte y)
    {
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, subMap);
        var state = fixture.Start();
        state.MapNumber = subMap;
        state.X = x;
        state.Y = y;
        state.ViewMode = OverworldState.SubMapViewMode;
        state.RefreshView();
        return state;
    }

    [Theory]
    [InlineData(Direction.North, 20, 19)]
    [InlineData(Direction.South, 20, 21)]
    [InlineData(Direction.East, 21, 20)]
    [InlineData(Direction.West, 19, 20)]
    public void Step_OpenGround_MovesOneCellAndFlipsTheToggle(Direction direction, int x, int y)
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
    public void Step_WaterOrMountains_IsRefusedAndTheStepUndone(Direction direction, int view)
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
    public void Step_OnFoot_FollowsThePassageTable(int view, bool passes)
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
    public void Step_OnFoot_CostsNineteenHundredthsOfFood()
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
    public void Step_BlockedOnFoot_StillCostsFood()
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
    public void Step_StarvingAtTheFirstCharge_SaysWhichStepsHadSounded(byte avatar, StepEffects expected)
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
    public void Step_FoodRunsOut_PlayerDiesAndTheRecordIsCleared()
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
    public void Step_MarshTile_CostsFiveHitPointsAndStillPasses()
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
    public void Step_MarshTileWithTooFewHitPoints_Dies()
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
    public void Step_RingFieldWithTheRing_PassesWithoutHurt()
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
    public void Step_RingFieldWithoutTheRingAndEnoughHitPoints_LosesTenHundred()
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
    public void Step_RingFieldWithoutTheRingAndTooFewHitPoints_Dies()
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
    public void Step_MovementTimerRunning_RefusesEveryStep()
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
    public void Step_Rocket_NeverMoves()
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
    public void Step_Ship_SailsOnWaterOnlyAndEatsNoFood(int view, bool passes)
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
    public void Step_ShipIntoMarsh_StillTakesTheTileDamageBeforeBeingRefused()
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
    public void Step_Plane_UsesTheFootRulesPlusTwoMoreRefusals(int view, bool passes)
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
    public void Step_Plane_SpendsFoodTwice()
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
    public void Step_Avatar22_RefusesMarshButOtherwiseWalks()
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
    public void Step_Avatar22_WalksOnGrassAndSpendsFoodTwice()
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
    public void Step_PlaneRunsOutOfFood_Dies()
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
    public void Step_WorldMapEdge_WrapsThePositionToTheOtherSide()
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
    public void Step_OffTheEdgeOfATown_ReturnsToTheSavedWorldPosition()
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
    public void Step_LeavingWithADestination_StampsTheRocketAndWritesNothing()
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
    public void Step_LeavingWithTheRocketOutsideTheMap_FaultsAndRestoresTheSubMap()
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
    public void Step_LeavingWithTheWorldMapFileGone_FaultsAndKeepsThePlayerInside()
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
    public void Step_LeavingWithThePlayerFileGone_FaultsAndRestoresTheSubMap()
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
    public void Step_InsideATownWithRoom_UsesTheSameTileRules()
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
