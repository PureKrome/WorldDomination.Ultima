namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenTheDefaultSettings_ShouldEqualTheM2Behaviour()
    {
        var options = new DisplayAudioOptions();
        (options.WindowWidth, options.WindowHeight).ShouldBe((640, 480));
        options.Fullscreen.ShouldBeFalse();
        options.Scaling.ShouldBe(FrameScaling.Fit);
        options.Aspect.ShouldBe(PixelAspect.Dos43);
        options.Volume.ShouldBe(100);
        options.Mute.ShouldBeFalse();
        options.Frame(640, 480).ShouldBe(FrameLayout.Frame(640, 480));
    }
}
