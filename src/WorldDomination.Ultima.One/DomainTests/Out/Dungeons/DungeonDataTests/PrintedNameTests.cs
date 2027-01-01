namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonDataTests;

/// <summary>OUT names, articles and coin lines (0761, b900, 3c31, 873d). Synthetic data only.</summary>
public sealed class PrintedNameTests
{
    [Theory]
    [InlineData(true, "Chest")]
    [InlineData(false, OutText.Mimic)]
    public void PrintedName_GivenTypeEleven_ShouldUseMimicOnlyWhereDosPrintsTheName(bool tableName, string expected)
    {
        // Arrange. 3c31 prints DS:085d for type 11; the 3ba5 sprite label uses the DS:3930 table name.
        const int type = 11;

        // Act.
        string name = tableName ? DungeonData.MonsterName(type) : DungeonData.PrintedName(type);

        // Assert.
        name.ShouldBe(expected);
    }
}
