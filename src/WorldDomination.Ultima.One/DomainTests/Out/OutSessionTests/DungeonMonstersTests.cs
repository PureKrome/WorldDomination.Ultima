namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class DungeonMonstersTests : OutSessionTestsBase
{
    [Fact]
    public void DungeonMonsters_GivenADungeon_ShouldListEachMonsterWithItsCellAndType()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();

        // Act.
        var monsters = session.DungeonMonsters;

        // Assert. Every listed monster is inside the grid with a type from the name table.
        monsters.ShouldAllBe(monster => monster.X >= 0 && monster.X < DungeonMap.Size && monster.Y >= 0 && monster.Y < DungeonMap.Size);
        monsters.ShouldAllBe(monster => monster.Type >= 0 && monster.Type < 25);
    }
}
