namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameLayoutTests;

public sealed class FrameTests
{
    [Theory]
    [InlineData(640, 480)]
    [InlineData(1920, 1080)]
    [InlineData(800, 1000)]
    [InlineData(336, 280)]
    [InlineData(10, 10)]
    public void Frame_GivenFitWithFourByThreePixels_ShouldBeTheOriginalRule(int width, int height) =>
        FrameLayout.Frame(width, height, FrameScaling.Fit, PixelAspect.Dos43).ShouldBe(FrameLayout.Frame(width, height));

    [Fact]
    public void Frame_GivenFitWithSquarePixels_ShouldBeEightByFiveAndCentred()
    {
        // The whole 480 high: width = min(640, 480 * 8 / 5 = 768) = 640, height = 400.
        FrameLayout.Frame(640, 480, FrameScaling.Fit, PixelAspect.Square).ShouldBe(new PixelRect(0, 40, 640, 400));

        // Tall window, width-bound: 800 x 1000: width 800, height 500.
        FrameLayout.Frame(800, 1000, FrameScaling.Fit, PixelAspect.Square).ShouldBe(new PixelRect(0, 250, 800, 500));

        // Wide window, height-bound: 1920 x 1080: width 1728, height 1080.
        var wide = FrameLayout.Frame(1920, 1080, FrameScaling.Fit, PixelAspect.Square);
        (wide.Width, wide.Height).ShouldBe((1728, 1080));
        wide.X.ShouldBe((1920 - 1728) / 2);
    }

    [Fact]
    public void Frame_GivenIntegerWithFourByThreePixels_ShouldUseWholeMultiplesOf320By240()
    {
        // 640 x 480: exactly 2x, so the default window is filled.
        FrameLayout.Frame(640, 480, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(0, 0, 640, 480));

        // 960 x 744: 3x, centred in the 24 spare rows.
        FrameLayout.Frame(960, 744, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(0, 12, 960, 720));

        // 1920 x 1080: min(1920 / 320 = 6, 1080 / 240 = 4) = 4.
        FrameLayout.Frame(1920, 1080, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(320, 60, 1280, 960));
    }

    [Fact]
    public void Frame_GivenIntegerWithSquarePixels_ShouldUseWholeMultiplesOf320By200()
    {
        // 640 x 480: min(2, 2) = 2 -> 640 x 400.
        FrameLayout.Frame(640, 480, FrameScaling.Integer, PixelAspect.Square).ShouldBe(new PixelRect(0, 40, 640, 400));

        // 1000 x 800: min(3, 4) = 3 -> 960 x 600.
        FrameLayout.Frame(1000, 800, FrameScaling.Integer, PixelAspect.Square).ShouldBe(new PixelRect(20, 100, 960, 600));
    }

    [Fact]
    public void Frame_GivenIntegerWhenNotEvenOneTimesFits_ShouldFallBackToFit()
    {
        FrameLayout.Frame(300, 280, FrameScaling.Integer, PixelAspect.Dos43)
            .ShouldBe(FrameLayout.Frame(300, 280, FrameScaling.Fit, PixelAspect.Dos43));
    }

    [Theory]
    [InlineData(FrameScaling.Fit, PixelAspect.Dos43)]
    [InlineData(FrameScaling.Fit, PixelAspect.Square)]
    [InlineData(FrameScaling.Integer, PixelAspect.Dos43)]
    [InlineData(FrameScaling.Integer, PixelAspect.Square)]
    public void Frame_GivenAnyScalingAndAspect_ShouldKeepTheFrameInsideTheWindow(FrameScaling scaling, PixelAspect aspect)
    {
        foreach ((int width, int height) in new[] { (336, 280), (640, 480), (960, 720), (1280, 960), (1920, 1080), (2560, 1440), (500, 2000) })
        {
            var frame = FrameLayout.Frame(width, height, scaling, aspect);
            frame.X.ShouldBeGreaterThanOrEqualTo(0);
            frame.Y.ShouldBeGreaterThanOrEqualTo(0);
            (frame.X + frame.Width).ShouldBeLessThanOrEqualTo(width);
            (frame.Y + frame.Height).ShouldBeLessThanOrEqualTo(height);
        }
    }

    [Fact]
    public void Frame_GivenTheDefaultWindow_ShouldFillItAsTheWinformsHostDid()
    {
        FrameLayout.Frame(640, 480).ShouldBe(new PixelRect(0, 0, 640, 480)); // The whole window: there is no strip (#182).
    }

    [Fact]
    public void Frame_GivenAWideOrATallWindow_ShouldLetterboxOrPillarbox()
    {
        FrameLayout.Frame(1920, 1080).ShouldBe(new PixelRect(240, 0, 1440, 1080));
        FrameLayout.Frame(800, 1000).ShouldBe(new PixelRect(0, 200, 800, 600));
    }

    [Fact]
    public void Frame_GivenTheMinimumSize_ShouldKeepTheFrameFourByThree()
    {
        var frame = FrameLayout.Frame(FrameLayout.MinimumWidth, FrameLayout.MinimumHeight);
        (frame.Width, frame.Height).ShouldBe((336, 252));
        frame.Height.ShouldBeGreaterThanOrEqualTo(240);
    }

    [Fact]
    public void Frame_GivenATinyOrEmptyWindow_ShouldStillGiveAValidFrame()
    {
        FrameLayout.Frame(10, 10).ShouldBe(new PixelRect(0, 1, 10, 7));
        FrameLayout.Frame(-1, -1).Width.ShouldBe(0);
    }
}
