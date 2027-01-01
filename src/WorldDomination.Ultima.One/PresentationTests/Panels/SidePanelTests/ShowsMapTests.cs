using static WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests.SidePanelFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

/// <summary>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</summary>
public sealed class ShowsMapTests
{
    [Fact]
    public void ShowsMap_GivenADungeon_ShouldShowTheMapButNotQuests()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;

        // Act.
        harness.StartOut(InDungeon());

        // Assert.
        panel.ShowsMap.ShouldBeTrue();
        panel.ShowsQuests.ShouldBeFalse();
    }
}
