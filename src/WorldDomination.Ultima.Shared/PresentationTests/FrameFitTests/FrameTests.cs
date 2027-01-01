namespace WorldDomination.Ultima.Shared.PresentationTests.FrameFitTests;

public sealed class FrameTests
{
    [Theory]
    [InlineData(640, 480, 0, 0, 640, 480)]
    [InlineData(960, 720, 0, 0, 960, 720)]
    [InlineData(1280, 960, 0, 0, 1280, 960)]
    [InlineData(1920, 1080, 240, 0, 1440, 1080)]
    [InlineData(800, 1000, 0, 200, 800, 600)]
    public void Frame_GivenFitAnd43_ShouldBeTheLargestCentred43Rectangle(int clientWidth, int clientHeight, int x, int y, int width, int height) =>
        FrameFit.Frame(clientWidth, clientHeight, FrameScaling.Fit, PixelAspect.Dos43).ShouldBe(new PixelRect(x, y, width, height));

    [Theory]
    [InlineData(640, 480, 0, 40, 640, 400)]
    [InlineData(960, 720, 0, 60, 960, 600)]
    [InlineData(800, 1000, 0, 250, 800, 500)]
    [InlineData(1920, 1080, 96, 0, 1728, 1080)]
    public void Frame_GivenFitAndSquare_ShouldBeEightToFive(int clientWidth, int clientHeight, int x, int y, int width, int height) =>
        FrameFit.Frame(clientWidth, clientHeight, FrameScaling.Fit, PixelAspect.Square).ShouldBe(new PixelRect(x, y, width, height));

    [Theory]
    [InlineData(1920, 1080, PixelAspect.Dos43, 320 * 4, 240 * 4)]
    [InlineData(1920, 1080, PixelAspect.Square, 320 * 5, 200 * 5)]
    [InlineData(960, 720, PixelAspect.Dos43, 960, 720)]
    [InlineData(1000, 700, PixelAspect.Square, 960, 600)]
    public void Frame_GivenIntegerScaling_ShouldBeAWholeMultipleOfTheBaseSizeAndCentred(int clientWidth, int clientHeight, PixelAspect aspect, int width, int height) =>
        FrameFit.Frame(clientWidth, clientHeight, FrameScaling.Integer, aspect).ShouldBe(new PixelRect((clientWidth - width) / 2, (clientHeight - height) / 2, width, height));

    [Fact]
    public void Frame_GivenIntegerScalingWhenNotEvenOneStepFits_ShouldFallBackToFit()
    {
        FrameFit.Frame(300, 200, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(FrameFit.Frame(300, 200, FrameScaling.Fit, PixelAspect.Dos43));
        FrameFit.Frame(400, 230, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(FrameFit.Frame(400, 230, FrameScaling.Fit, PixelAspect.Dos43));
    }

    [Fact]
    public void Frame_GivenADegenerateWindow_ShouldGiveAnEmptyFrame()
    {
        FrameFit.Frame(0, 0, FrameScaling.Fit, PixelAspect.Dos43).ShouldBe(new PixelRect(0, 0, 0, 0));
        FrameFit.Frame(-5, -5, FrameScaling.Integer, PixelAspect.Square).Width.ShouldBe(0);
    }
}
