namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundPlayerTests;

public sealed class FeedTests : SpeakerSoundPlayerTestsBase
{
    [Fact]
    public void Feed_GivenNoSound_ShouldKeepTheDeviceRunningOnSilence()
    {
        // Arrange.
        var player = new SpeakerSoundPlayer(_device);

        // Act.
        player.Feed();
        player.Feed();

        // Assert. The second call finds the device full.
        _device.PendingChunks.ShouldBe(4);
        _device.Samples.Count.ShouldBe(4 * 441);
        _device.Samples.ShouldAllBe(sample => sample == 0);
    }

    [Fact]
    public void Feed_GivenAPlay_ShouldDeliverTheWholeSoundThenSilence()
    {
        // Arrange.
        var player = new SpeakerSoundPlayer(_device);
        short[] beep = SpeakerSampleRenderer.Render(Beep);
        player.Play(Beep);

        // Act. The beep is 7,227 samples, 17 chunks of 441 (7,497).
        while (_device.Samples.Count < 7_497)
        {
            _device.PendingChunks = 3;
            player.Feed();
        }

        // Assert.
        _device.Samples.Take(beep.Length).ShouldBe(beep);
        _device.Samples.Skip(beep.Length).ShouldBe(new short[7_497 - 7_227]);
    }

    [Fact]
    public void Feed_GivenNoDevice_ShouldStopAfterOneChunkAndLetTheSoundPass()
    {
        // Arrange.
        var player = new SpeakerSoundPlayer(_device);
        player.Play(Beep);
        _device.IsWorking = false;

        // Act. 17 lost chunks cover the beep.
        for (int i = 0; i < 17; i++)
        {
            player.Feed();
        }

        _device.IsWorking = true;
        player.Feed();

        // Assert.
        _device.Attempts.ShouldBe(17 + 4);
        _device.Samples.ShouldAllBe(sample => sample == 0);
    }
}
