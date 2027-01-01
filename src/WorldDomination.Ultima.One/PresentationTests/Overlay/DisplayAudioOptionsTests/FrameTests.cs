namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class FrameTests
{
    [Fact]
    public void Frame_GivenIntegerScalingAndSquareAspect_ShouldFollowTheChosenScalingAndAspect()
    {
        var options = new DisplayAudioOptions();
        options.Set(DisplayAudioOptions.ScalingId, new OptionValue.Text("integer"));
        options.Set(DisplayAudioOptions.AspectId, new OptionValue.Text("square"));
        options.Frame(1000, 800).ShouldBe(new PixelRect(20, 100, 960, 600));
    }
}
