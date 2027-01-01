using static WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests.DisplayAudioOptionsFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class SetTests
{
    [Fact]
    public void Set_GivenEveryShippedWindowSizeChoice_ShouldUnderstandIt()
    {
        foreach (var choice in ShippedDescriptor().Find(DisplayAudioOptions.WindowSizeId)!.Choices!)
        {
            var options = new DisplayAudioOptions();
            options.Set(DisplayAudioOptions.WindowSizeId, new OptionValue.Text(choice.Value)).ShouldBeTrue();
            $"{options.WindowWidth} x {options.WindowHeight}".ShouldBe(choice.Label);
        }
    }

    [Fact]
    public void Set_GivenALiveChange_ShouldUpdateOneOptionAndRestoreTheDefaultWhenNull()
    {
        var options = new DisplayAudioOptions();
        options.Set(DisplayAudioOptions.AspectId, new OptionValue.Text("square")).ShouldBeTrue();
        options.Set(DisplayAudioOptions.VolumeId, new OptionValue.Int(30)).ShouldBeTrue();
        options.Set(DisplayAudioOptions.FullscreenId, new OptionValue.Bool(true)).ShouldBeTrue();
        options.Aspect.ShouldBe(PixelAspect.Square);
        options.Volume.ShouldBe(30);
        options.Fullscreen.ShouldBeTrue();

        options.Set(DisplayAudioOptions.AspectId, null).ShouldBeTrue();
        options.Set(DisplayAudioOptions.VolumeId, null).ShouldBeTrue();
        options.Set(DisplayAudioOptions.FullscreenId, null).ShouldBeTrue();
        options.Aspect.ShouldBe(PixelAspect.Dos43);
        options.Volume.ShouldBe(100);
        options.Fullscreen.ShouldBeFalse();
        options.Set("video", new OptionValue.Text("cga")).ShouldBeFalse();
    }
}
