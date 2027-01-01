using static WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests.SidePanelMapFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Domain.Out.OutSessionTests;

/// <summary>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</summary>
public sealed class DungeonNameTests
{
    [Fact]
    public void DungeonName_GivenTheEntryDungeon_ShouldGiveTheGameNameLevelAndFacingLabel()
    {
        // Arrange.
        var session = InDungeon();

        // Act.
        string name = OutSession.DungeonName(48, 11);
        string level = OutSession.DungeonLevelText(session.DungeonFloor!.Value);

        // Assert.
        name.ShouldBe("The Unholy Hole");
        level.ShouldBe("Level  1");
        session.DungeonFacingLabel!.Trim().ShouldBe("South");
    }
}
