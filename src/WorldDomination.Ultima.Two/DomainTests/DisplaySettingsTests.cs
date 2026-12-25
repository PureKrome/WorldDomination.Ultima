using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class DisplaySettingsTests
{
    [Fact]
    public void Default_IsTheFaithfulLookThePortAlwaysHad()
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

    [Theory]
    [InlineData("2x", 2, 640, 480)]
    [InlineData("3x", 3, 960, 720)]
    [InlineData("4x", 4, 1280, 960)]
    public void FromText_ReadsTheWindowSizes(string text, int scale, int width, int height)
    {
        var display = DisplaySettings.FromText(text, null, null, null);

        display.WindowScale.ShouldBe(scale);
        (display.WindowWidth, display.WindowHeight).ShouldBe((width, height));
        display.WindowSizeText.ShouldBe(text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1x")]
    [InlineData("5x")]
    [InlineData("3")]
    [InlineData("3xx")]
    [InlineData("big")]
    public void FromText_AnUnknownWindowSize_IsTheDefault(string text) =>
        DisplaySettings.FromText(text, null, null, null).WindowScale.ShouldBe(DisplaySettings.DefaultScale);

    [Fact]
    public void FromText_ReadsTheOtherChoices_AndIgnoresUnknownTexts()
    {
        var chosen = DisplaySettings.FromText("2x", true, "integer", "square");
        var unknown = DisplaySettings.FromText("2x", false, "stretch", "wide");

        (chosen.Fullscreen, chosen.IntegerScaling, chosen.SquarePixels).ShouldBe((true, true, true));
        (chosen.ScalingText, chosen.AspectText).ShouldBe(("integer", "square"));
        (unknown.Fullscreen, unknown.IntegerScaling, unknown.SquarePixels).ShouldBe((false, false, false));
    }
}
