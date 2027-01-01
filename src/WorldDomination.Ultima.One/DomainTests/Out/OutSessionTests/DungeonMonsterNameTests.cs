namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class DungeonMonsterNameTests
{
    [Theory]
    [InlineData(1, "Skeleton")]
    [InlineData(11, "Mimic")]
    [InlineData(24, "Balron")]
    public void DungeonMonsterName_GivenEachMonsterType_ShouldBeTheNameTheGamePrints(int type, string name) =>
        OutSession.DungeonMonsterName(type).ShouldBe(name);
}
