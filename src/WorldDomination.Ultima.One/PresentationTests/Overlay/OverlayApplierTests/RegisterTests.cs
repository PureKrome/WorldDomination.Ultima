namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayApplierTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class RegisterTests
{
    [Fact]
    public void Register_GivenABlankIdOrANullHandler_ShouldThrowForEach()
    {
        // Arrange.
        var applier = new OverlayApplier();

        // Act.
        var blank = Record.Exception(() => applier.Register(" ", _ => OptionApplyOutcome.Applied));
        var noHandler = Record.Exception(() => applier.Register("video", null!));

        // Assert.
        blank.ShouldBeOfType<ArgumentException>();
        noHandler.ShouldBeOfType<ArgumentNullException>();
    }
}
