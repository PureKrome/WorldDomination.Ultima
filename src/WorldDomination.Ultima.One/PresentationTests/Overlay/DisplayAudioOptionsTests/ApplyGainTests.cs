namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class ApplyGainTests
{
    [Fact]
    public void ApplyGain_GivenFullVolume_ShouldLeaveSamplesUnchanged()
    {
        short[] samples = [short.MinValue, -1000, 0, 1000, short.MaxValue];
        short[] copy = [.. samples];
        new DisplayAudioOptions().ApplyGain(samples);
        samples.ShouldBe(copy);
    }

    [Fact]
    public void ApplyGain_GivenHalfVolume_ShouldScaleSamplesLinearly()
    {
        var options = new DisplayAudioOptions();
        options.Set(DisplayAudioOptions.VolumeId, new OptionValue.Int(50));
        short[] samples = [short.MinValue, -1000, 0, 1001, short.MaxValue];
        options.ApplyGain(samples);
        samples.ShouldBe([-16384, -500, 0, 500, 16383]);
    }

    [Fact]
    public void ApplyGain_GivenMuteOrZeroVolume_ShouldGiveSilenceAndRestoreSoundWhenUnmuted()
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
