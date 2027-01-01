using static WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests.DisplayAudioOptionsFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class FromTests
{
    [Fact]
    public void From_GivenTheShippedDescriptorDefaults_ShouldResolveToTheClassDefaults()
    {
        var resolved = DisplayAudioOptions.From(EffectiveSettings.Resolve(ShippedDescriptor(), null, null));
        resolved.WindowScale.ShouldBe(2);
        resolved.Fullscreen.ShouldBeFalse();
        resolved.Scaling.ShouldBe(FrameScaling.Fit);
        resolved.Aspect.ShouldBe(PixelAspect.Dos43);
        resolved.Volume.ShouldBe(100);
        resolved.Mute.ShouldBeFalse();
    }

    [Fact]
    public void From_GivenSavedValues_ShouldReadThemAtStart()
    {
        string settings = """{ "windowSize": "4x", "fullscreen": true, "scaling": "integer", "aspect": "square", "volume": 40, "mute": true }""";
        var options = DisplayAudioOptions.From(EffectiveSettings.Resolve(ShippedDescriptor(), settings, null));
        (options.WindowWidth, options.WindowHeight).ShouldBe((1280, 960));
        options.Fullscreen.ShouldBeTrue();
        options.Scaling.ShouldBe(FrameScaling.Integer);
        options.Aspect.ShouldBe(PixelAspect.Square);
        options.Volume.ShouldBe(40);
        options.Mute.ShouldBeTrue();
    }

    [Fact]
    public void From_GivenIllegalSavedValues_ShouldFallBackToTheDefaults()
    {
        string settings = """{ "windowSize": "9x", "volume": 500, "scaling": 3 }""";
        var options = DisplayAudioOptions.From(EffectiveSettings.Resolve(ShippedDescriptor(), settings, null));
        options.WindowScale.ShouldBe(2);
        options.Volume.ShouldBe(100);
        options.Scaling.ShouldBe(FrameScaling.Fit);
    }

    [Fact]
    public void From_GivenNoDescriptorOrNoEntry_ShouldKeepTheDefaults()
    {
        DisplayAudioOptions.From(null).Volume.ShouldBe(100);
        var bare = OptionsDescriptor.Parse("""{ "schemaVersion": 1, "game": "ultima1", "options": [] }""").ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        DisplayAudioOptions.From(EffectiveSettings.Resolve(bare, null, null)).WindowScale.ShouldBe(2);
    }
}
