namespace WorldDomination.Ultima.Two.DomainTests.Launcher.DisplaySettingsTests;

public sealed class FromTextTests
{
    [Theory]
    [InlineData("2x", 2, 640, 480)]
    [InlineData("3x", 3, 960, 720)]
    [InlineData("4x", 4, 1280, 960)]
    public void FromText_GivenWindowSizeTexts_ShouldReadTheWindowSizes(string text, int scale, int width, int height)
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
    public void FromText_GivenAnUnknownWindowSize_ShouldBeTheDefault(string text) =>
        DisplaySettings.FromText(text, null, null, null).WindowScale.ShouldBe(DisplaySettings.DefaultScale);

    [Fact]
    public void FromText_GivenTheOtherChoices_ShouldReadThemAndIgnoreUnknownTexts()
    {
        var chosen = DisplaySettings.FromText("2x", true, "integer", "square");
        var unknown = DisplaySettings.FromText("2x", false, "stretch", "wide");

        (chosen.Fullscreen, chosen.IntegerScaling, chosen.SquarePixels).ShouldBe((true, true, true));
        (chosen.ScalingText, chosen.AspectText).ShouldBe(("integer", "square"));
        (unknown.Fullscreen, unknown.IntegerScaling, unknown.SquarePixels).ShouldBe((false, false, false));
    }
}
