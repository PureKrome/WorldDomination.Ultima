namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMoveTests;

public sealed class BackTests
{
    [Theory]
    [InlineData(0x80, true)]
    [InlineData(0x02, true)]
    [InlineData(0x10, false)]
    [InlineData(0x40, false)]
    public void Back_GivenTheCellBehindIsSolidOrHasAMonster_ShouldBeBlocked(int cell, bool blocked)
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
}
