using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Presentation;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class DisplayAudioOptionsTests
{
    private static OptionsDescriptor ShippedDescriptor() =>
        OptionsDescriptor.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ultima1.options.json")))
            .ShouldBeOfType<DescriptorResult.Valid>().Descriptor;

    [Fact]
    public void Defaults_equal_the_m2_behaviour()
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

    [Fact]
    public void The_shipped_descriptor_defaults_resolve_to_the_class_defaults()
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
    public void Every_option_the_class_handles_is_in_the_shipped_descriptor_as_a_live_option()
    {
        var descriptor = ShippedDescriptor();
        foreach (string id in DisplayAudioOptions.Ids)
        {
            descriptor.Find(id).ShouldNotBeNull().Scope.ShouldBe(OptionScope.Live);
        }
    }

    [Fact]
    public void Every_shipped_window_size_choice_is_understood()
    {
        foreach (var choice in ShippedDescriptor().Find(DisplayAudioOptions.WindowSizeId)!.Choices!)
        {
            var options = new DisplayAudioOptions();
            options.Set(DisplayAudioOptions.WindowSizeId, new OptionValue.Text(choice.Value)).ShouldBeTrue();
            $"{options.WindowWidth} x {options.WindowHeight}".ShouldBe(choice.Label);
        }
    }

    [Fact]
    public void Saved_values_are_read_at_start()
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
    public void Illegal_saved_values_fall_back_to_the_defaults()
    {
        string settings = """{ "windowSize": "9x", "volume": 500, "scaling": 3 }""";
        var options = DisplayAudioOptions.From(EffectiveSettings.Resolve(ShippedDescriptor(), settings, null));
        options.WindowScale.ShouldBe(2);
        options.Volume.ShouldBe(100);
        options.Scaling.ShouldBe(FrameScaling.Fit);
    }

    [Fact]
    public void Without_a_descriptor_or_an_entry_the_defaults_stand()
    {
        DisplayAudioOptions.From(null).Volume.ShouldBe(100);
        var bare = OptionsDescriptor.Parse("""{ "schemaVersion": 1, "game": "ultima1", "options": [] }""").ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        DisplayAudioOptions.From(EffectiveSettings.Resolve(bare, null, null)).WindowScale.ShouldBe(2);
    }

    [Fact]
    public void A_live_change_updates_one_option_and_null_restores_the_default()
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

    [Fact]
    public void Frame_follows_the_chosen_scaling_and_aspect()
    {
        var options = new DisplayAudioOptions();
        options.Set(DisplayAudioOptions.ScalingId, new OptionValue.Text("integer"));
        options.Set(DisplayAudioOptions.AspectId, new OptionValue.Text("square"));
        options.Frame(1000, 800).ShouldBe(new PixelRect(20, 100, 960, 600));
    }

    [Fact]
    public void Full_volume_leaves_samples_unchanged()
    {
        short[] samples = [short.MinValue, -1000, 0, 1000, short.MaxValue];
        short[] copy = [.. samples];
        new DisplayAudioOptions().ApplyGain(samples);
        samples.ShouldBe(copy);
    }

    [Fact]
    public void Volume_scales_samples_linearly()
    {
        var options = new DisplayAudioOptions();
        options.Set(DisplayAudioOptions.VolumeId, new OptionValue.Int(50));
        short[] samples = [short.MinValue, -1000, 0, 1001, short.MaxValue];
        options.ApplyGain(samples);
        samples.ShouldBe([-16384, -500, 0, 500, 16383]);
    }

    [Fact]
    public void Mute_and_zero_volume_give_silence_and_unmuting_restores_sound()
    {
        var options = new DisplayAudioOptions();
        short[] samples = [1000, -1000, 5];
        options.Set(DisplayAudioOptions.MuteId, new OptionValue.Bool(true));
        options.ApplyGain(samples);
        samples.ShouldAllBe(sample => sample == 0);

        options.Set(DisplayAudioOptions.MuteId, new OptionValue.Bool(false));
        options.Set(DisplayAudioOptions.VolumeId, new OptionValue.Int(0));
        short[] second = [1000, -1000];
        options.ApplyGain(second);
        second.ShouldAllBe(sample => sample == 0);

        options.Set(DisplayAudioOptions.VolumeId, null);
        short[] third = [1000];
        options.ApplyGain(third);
        third.ShouldBe([1000]);
    }
}
