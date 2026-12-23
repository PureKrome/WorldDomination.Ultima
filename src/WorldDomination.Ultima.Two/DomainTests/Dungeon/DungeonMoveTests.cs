using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

public sealed class DungeonMoveTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Forward_OpenCell_MovesOneStepAlongTheFacing(int map)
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
    public void Forward_WallOrMonsterAhead_IsBlockedWithABeep(int cell)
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
    public void Forward_DoorOrOtherCellAhead_Passes(int cell)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(6, 5, (byte)cell);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom(0));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Moved);
    }

    [Fact]
    public void Forward_AtTheEdge_WrapsTheByteWithMask3F()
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
    public void Forward_RandomBelowTheLevelWithATool_EscapesAndPutsTheLightOut()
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
    public void Forward_TrapWithNoTools_KillsThePlayer()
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
    public void Forward_RandomNotBelowTheLevel_HasNoTrap(int level, int roll)
    {
        // Arrange.
        var world = new DungeonWorld(level: (byte)level);

        // Act.
        var result = DungeonMove.Forward(world.State, new QueueRandom((byte)roll));

        // Assert.
        result.Outcome.ShouldBe(DungeonMoveOutcome.Moved);
    }

    [Theory]
    [InlineData(0x80, true)]
    [InlineData(0x02, true)]
    [InlineData(0x10, false)]
    [InlineData(0x40, false)]
    public void Back_CellBehind_IsBlockedBySolidBitOrMonster(int cell, bool blocked)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(4, 5, (byte)cell);

        // Act.
        var result = DungeonMove.Back(world.State);

        // Assert.
        result.Outcome.ShouldBe(blocked ? DungeonMoveOutcome.Blocked : DungeonMoveOutcome.Moved);
        world.State.X.ShouldBe((byte)(blocked ? 5 : 4));
        world.State.FacingX.ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(1, 0, 0, -1, 0, 1)]
    [InlineData(0, -1, -1, 0, 1, 0)]
    [InlineData(-1, 0, 0, 1, 0, -1)]
    [InlineData(0, 1, 1, 0, -1, 0)]
    public void Turn_EachFacing_RotatesLeftAndRight(int x, int y, int leftX, int leftY, int rightX, int rightY)
    {
        // Arrange.
        var left = new DungeonWorld();
        var right = new DungeonWorld();
        (left.State.FacingX, left.State.FacingY) = (unchecked((byte)x), unchecked((byte)y));
        (right.State.FacingX, right.State.FacingY) = (unchecked((byte)x), unchecked((byte)y));

        // Act.
        DungeonMove.TurnLeft(left.State);
        DungeonMove.TurnRight(right.State);

        // Assert.
        DungeonState.Viewpoint(left.State).FacingX.ShouldBe((sbyte)leftX);
        DungeonState.Viewpoint(left.State).FacingY.ShouldBe((sbyte)leftY);
        DungeonState.Viewpoint(right.State).FacingX.ShouldBe((sbyte)rightX);
        DungeonState.Viewpoint(right.State).FacingY.ShouldBe((sbyte)rightY);
    }

    [Fact]
    public void TakeSleepTurn_ActionBlocked_CountsDownAndPrintsZs()
    {
        // Arrange.
        var world = new DungeonWorld();
        world.State.ActionBlockTimer = 2;

        // Act.
        var result = DungeonMove.TakeSleepTurn(world.State);

        // Assert.
        result.ShouldNotBeNull().Text.ShouldBe(new string('Z', 20));
        world.State.ActionBlockTimer.ShouldBe((byte)1);
    }

    [Fact]
    public void TakeSleepTurn_NotBlocked_ReturnsNothing()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var result = DungeonMove.TakeSleepTurn(world.State);

        // Assert.
        result.ShouldBeNull();
    }

    [Fact]
    public void Pass_InADungeon_ChangesNothing()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var result = DungeonMove.Pass(world.State);

        // Assert.
        result.Text.ShouldBe("PASS");
        (world.State.X, world.State.Y).ShouldBe(((byte)5, (byte)5));
    }

    [Fact]
    public void Forward_OnAWorldMap_IsRefused()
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
