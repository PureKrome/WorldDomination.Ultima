using static WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests.SidePanelFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

/// <summary>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</summary>
public sealed class ShowsQuestsTests
{
    [Fact]
    public void ShowsQuests_GivenTheOverworld_ShouldShowQuestsButNotTheMap()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;

        // Act.
        harness.StartOut(WithQuests());

        // Assert.
        panel.ShowsQuests.ShouldBeTrue();
        panel.ShowsMap.ShouldBeFalse();
        panel.IsVisible.ShouldBeTrue();
    }
}
