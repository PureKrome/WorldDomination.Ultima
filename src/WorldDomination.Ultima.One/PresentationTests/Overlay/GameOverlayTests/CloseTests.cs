namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class CloseTests
{
    [Fact]
    public void Close_GivenTheOverlayWasOpenOrNot_ShouldRedrawTheGameFrameOnceAndOnlyWhenItWasOpen()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        int redraws = harness.Redraws;

        // Act.
        harness.Overlay.Close();
        harness.Overlay.Close();

        // Assert.
        (harness.Redraws - redraws).ShouldBe(1);
    }
}
