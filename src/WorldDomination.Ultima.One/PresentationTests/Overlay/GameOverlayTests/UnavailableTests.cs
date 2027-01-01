using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class UnavailableTests
{
    [Fact]
    public void Unavailable_GivenAMissingDescriptor_ShouldShowTheReasonAndStillCloseOnEscape()
    {
        // Arrange.
        using var harness = new OverlayHarness(descriptorJson: null);
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));
        harness.Overlay.PressKey(K(HostKey.Enter));
        harness.Overlay.PressKey(K(HostKey.Left));
        harness.Overlay.PressKey(K(HostKey.Up));
        bool open = harness.Overlay.IsOpen;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        harness.Overlay.Unavailable.ShouldBe("Options are not available: ultima1.options.json was not found beside the game.");
        harness.Overlay.Rows.ShouldBeEmpty();
        open.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
    }
}
