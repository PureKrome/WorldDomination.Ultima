namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The quest log (#164, enhancements 8): one test per quest state, each line a ported game string and nothing else.</summary>
public sealed class DungeonNameTests
{
    [Fact]
    public void DungeonName_GivenADungeonLocationAndLevel_ShouldBeTheGameStrings()
    {
        // Act.
        string name = OutSession.DungeonName(48, 11);
        string level = OutSession.DungeonLevelText(7);
        string none = OutSession.DungeonName(0, 0);

        // Assert.
        name.ShouldBe("The Unholy Hole");
        level.ShouldBe("Level  7");
        none.ShouldBe("?");
    }
}
