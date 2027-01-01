namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMoveTests;

public sealed class ForwardTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Forward_GivenAnOpenCell_ShouldMoveOneStepAlongTheFacing(int map)
    {
        // Arrange.
        var world = new DungeonWorld(map: (byte)map);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Moved);
        result.Text.ShouldBe("ADVANCE");
        (world.State.X, world.State.Y).ShouldBe(((byte)6, (byte)5));
    }

    [Theory]
    [InlineData(0x80)]
    [InlineData(0x01)]
    [InlineData(0x17)]
    public void Forward_GivenAWallOrMonsterAhead_ShouldBeBlockedWithABeep(int cell)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(6, 5, (byte)cell);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        result.Text.ShouldBe("ADVANCE-BLOCKED!");
        result.End.ShouldBe(CommandEnd.Beeped);
        world.State.X.ShouldBe((byte)5);
    }

    [Theory]
    [InlineData(0xc0)]
    [InlineData(0x90)]
    [InlineData(0x10)]
    public void Forward_GivenADoorOrOtherCellAhead_ShouldPass(int cell)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(6, 5, (byte)cell);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Moved);
    }

    [Fact]
    public void Forward_GivenTheEdge_ShouldWrapTheByteWithMask3F()
    {
        // Arrange.
        var world = new DungeonWorld();
        world.State.X = 0;
        world.State.FacingX = 0xff;

        // Act.
        DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        world.State.X.ShouldBe((byte)0x3f);
    }

    [Fact]
    public void Forward_GivenRandomBelowTheLevelAndATool_ShouldEscapeAndPutTheLightOut()
    {
        // Arrange.
        var world = new DungeonWorld(level: 3);
        world.State.StepToggle = 0x50;
        world.Record[PlayerOffsets.Tools] = 0x10;

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(2));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.TrapEscaped);
        result.Text.ShouldBe("ADVANCE\nARGH! A TRAP!\nESCAPED! BY USE OF TOOLS!");
        world.Record[PlayerOffsets.Tools].ShouldBe((byte)0x09);
        world.State.StepToggle.ShouldBe((byte)0);
    }

    [Fact]
    public void Forward_GivenATrapAndNoTools_ShouldKillThePlayer()
    {
        // Arrange.
        var world = new DungeonWorld(level: 3);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Died);
        world.Record[DungeonWorld.HitPoints].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    public void Forward_GivenRandomNotBelowTheLevel_ShouldHaveNoTrap(int level, int roll)
    {
        // Arrange.
        var world = new DungeonWorld(level: (byte)level);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom((byte)roll));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Moved);
    }

    [Fact]
    public void Forward_GivenAWorldMap_ShouldBeRefused()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var act = () => DungeonMove.Forward(state, new QueueRandom());

        // Assert.
        act.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
