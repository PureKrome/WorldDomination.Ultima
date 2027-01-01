namespace WorldDomination.Ultima.One.DomainTests.Saves.DungeonMapBookTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class ResetLevelTests
{
    [Fact]
    public void ResetLevel_GivenAnUnknownLevel_ShouldChangeNothing()
    {
        // Arrange.
        var book = new DungeonMapBook();

        // Act.
        bool changed = book.ResetLevel(48, 11, 3, (_, _) => DungeonMapFeature.Wall);

        // Assert.
        changed.ShouldBeFalse();
        book.Maps.ShouldBeEmpty();
    }
}
