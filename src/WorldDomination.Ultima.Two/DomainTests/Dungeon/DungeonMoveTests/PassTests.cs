namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMoveTests;

public sealed class PassTests
{
    [Fact]
    public void Pass_GivenADungeon_ShouldChangeNothing()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var result = DungeonMove.Pass(world.State);

        // Assert.
        result.Text.ShouldBe("PASS");
        (world.State.X, world.State.Y).ShouldBe(((byte)5, (byte)5));
    }
}
