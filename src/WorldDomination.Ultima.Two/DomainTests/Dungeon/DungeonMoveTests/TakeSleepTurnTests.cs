namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMoveTests;

public sealed class TakeSleepTurnTests
{
    [Fact]
    public void TakeSleepTurn_GivenTheActionIsBlocked_ShouldCountDownAndPrintZs()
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
    public void TakeSleepTurn_GivenNotBlocked_ShouldReturnNothing()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var result = DungeonMove.TakeSleepTurn(world.State);

        // Assert.
        result.ShouldBeNull();
    }
}
