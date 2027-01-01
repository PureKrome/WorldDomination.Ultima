namespace WorldDomination.Ultima.Two.DomainTests.Launcher.DisplaySettingsTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenTheDefaultSettings_ShouldBeTheFaithfulLookThePortAlwaysHad()
    {
        // Act.
        var display = new DisplaySettings();

        // Assert: a 960 x 720 window, windowed, fit, 4:3.
        (display.WindowWidth, display.WindowHeight).ShouldBe((960, 720));
        display.Fullscreen.ShouldBeFalse();
        display.IntegerScaling.ShouldBeFalse();
        display.SquarePixels.ShouldBeFalse();
        (display.WindowSizeText, display.ScalingText, display.AspectText).ShouldBe(("3x", "fit", "4:3"));
        DisplaySettings.FromText(null, null, null, null).ShouldBe(display);
    }
}
