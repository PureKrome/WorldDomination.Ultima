using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;
using static WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests.SidePanelStatsFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

/// <summary>
/// <para>The side panel's turn counter and overworld coordinates lines: when each shows and what it says.</para>
/// <para>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</para>
/// </summary>
public sealed class IsVisibleTests
{
    [Fact]
    public void IsVisible_GivenTheTurnAndCoordinatesOptionsOff_ShouldShowNeitherLine()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel();
        using var scope = harness;

        // Act.
        harness.StartOut(Overworld());

        // Assert.
        panel.ShowsTurns.ShouldBeFalse();
        panel.ShowsCoordinates.ShouldBeFalse();
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void IsVisible_GivenTheTurnAndCoordinatesOptionsOnBeforeOut_ShouldNotBeVisible()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel(SidePanelStatsFixture.BothOn);
        using var scope = harness;

        // Act.
        bool visible = panel.IsVisible;

        // Assert.
        visible.ShouldBeFalse();
    }

    [Fact]
    public void IsVisible_GivenBothOptionsOff_ShouldNeverBeVisible()
    {
        // Arrange.
        var (harness, panel) = SidePanelFixture.Panel();
        using var scope = harness;

        // Act.
        harness.StartOut(SidePanelFixture.InDungeon());

        // Assert.
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void IsVisible_GivenBothOptionsOnBeforeOut_ShouldNotBeVisible()
    {
        // Arrange.
        var (harness, panel) = SidePanelFixture.Panel(SidePanelFixture.BothOn);
        using var scope = harness;

        // Act.
        bool visible = panel.IsVisible;

        // Assert.
        visible.ShouldBeFalse();
    }
}
