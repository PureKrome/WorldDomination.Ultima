namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameLayoutTests;

/// <summary>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</summary>
public sealed class WithPanelTests
{
    [Fact]
    public void WithPanel_GivenFitScalingAtFullHd_ShouldShareTheWidthAndCentreThePair()
    {
        // Act.
        var (frame, panel) = FrameLayout.WithPanel(1920, 1080, FrameScaling.Fit, PixelAspect.Dos43);

        // Assert. The frame gets 640/896 of the width and stays 4:3; the panel is as tall and 256/640 as wide, right beside it.
        frame.ShouldBe(new PixelRect(0, 26, 1371, 1028));
        panel.ShouldBe(new PixelRect(1371, 26, 548, 1028));
    }

    [Fact]
    public void WithPanel_GivenIntegerScalingAtFullHd_ShouldKeepWholeScalesForBoth()
    {
        // Act.
        var (frame, panel) = FrameLayout.WithPanel(1920, 1080, FrameScaling.Integer, PixelAspect.Dos43);

        // Assert. 4x: the frame is 1280 x 960 and the panel 128 x 4 = 512 wide; the pair (1792) is centred.
        frame.ShouldBe(new PixelRect(64, 60, 1280, 960));
        panel.ShouldBe(new PixelRect(1344, 60, 512, 960));
    }
}
