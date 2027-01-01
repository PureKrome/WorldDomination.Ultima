namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMoveTests;

public sealed class TurnLeftTests
{
    [Theory]
    [InlineData(1, 0, 0, -1, 0, 1)]
    [InlineData(0, -1, -1, 0, 1, 0)]
    [InlineData(-1, 0, 0, 1, 0, -1)]
    [InlineData(0, 1, 1, 0, -1, 0)]
    public void TurnLeft_GivenEachFacing_ShouldRotateLeftAndRight(int x, int y, int leftX, int leftY, int rightX, int rightY)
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
}
