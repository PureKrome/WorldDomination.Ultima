using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.DungeonCombatFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.KeepLevelChangesFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenEpochContents_ShouldContinueTheItemStreamIntoThreeSpawns()
    {
        // Arrange.
        var random = new DungeonRandom(0);

        // Act.
        var grid = CreateRun(random).Grid;

        // Assert.
        (grid.MonsterAt((1, 5)), grid.HitsAt((1, 5))).ShouldBe((4, 16));
        (grid.MonsterAt((5, 9)), grid.HitsAt((5, 9))).ShouldBe((2, 14));
        (grid.MonsterAt((9, 9)), grid.HitsAt((9, 9))).ShouldBe((1, 13));
        grid.MonsterAt((1, 1)).ShouldBe(DungeonLevel.Empty);
    }

    [Fact]
    public void Constructor_GivenANewVisit_ShouldStartFromTheLayoutWhateverWasKeptBefore()
    {
        // Arrange. A visit that kept a destroyed field across ladders.
        var first = Run();
        var field = First(first.Grid, DungeonCell.Field);
        first.Grid[field.X, field.Y] = DungeonCell.Open;
        DownAndBack(first, keepFirst: true, keepSecond: true);

        // Act. Leaving the dungeon ends the run; entering again starts a new one.
        var second = Run();

        // Assert.
        first.Grid[field.X, field.Y].ShouldBe(DungeonCell.Open);
        second.Grid[field.X, field.Y].ShouldBe(DungeonCell.Field);
    }
}
