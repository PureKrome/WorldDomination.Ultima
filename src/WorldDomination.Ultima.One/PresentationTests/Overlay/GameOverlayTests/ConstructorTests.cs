namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenMissingParts_ShouldThrowArgumentNullException()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        var descriptor = OptionsDescriptor.Parse(OverlayHarness.DescriptorJson);
        var writer = SettingsWriter.ForDisk(harness.SettingsPath);

        // Act.
        var noRunner = Record.Exception(() => new GameOverlay(null!, descriptor, null, null, writer));
        var noDescriptor = Record.Exception(() => new GameOverlay(harness.Runner, null!, null, null, writer));
        var noWriter = Record.Exception(() => new GameOverlay(harness.Runner, descriptor, null, null, null!));

        // Assert.
        noRunner.ShouldBeOfType<ArgumentNullException>();
        noDescriptor.ShouldBeOfType<ArgumentNullException>();
        noWriter.ShouldBeOfType<ArgumentNullException>();
    }
}
