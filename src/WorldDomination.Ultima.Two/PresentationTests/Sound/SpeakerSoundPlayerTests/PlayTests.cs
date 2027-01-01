namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundPlayerTests;

public sealed class PlayTests : SpeakerSoundPlayerTestsBase
{
    [Fact]
    public void Play_GivenTheFiveSoundsOfOneAction_ShouldHearThemWholeBehindTwoOtherActions()
    {
        // Arrange. The dungeon trap (28cd-28d9): 5e3b, then 5ef2 four times.
        var player = new SpeakerSoundPlayer(_device);
        SpeakerTimeline first = Sound(SpeakerSound.Sweep5e3b);
        SpeakerTimeline second = Sound(SpeakerSound.Sweep5ef2);
        short[] beep = SpeakerSampleRenderer.Render(Beep);
        short[] sweep = SpeakerSampleRenderer.Render(second);
        short[] expected = [.. beep, .. SpeakerSampleRenderer.Render(first), .. sweep, .. sweep, .. sweep, .. sweep, .. beep];

        // Act. The beep plays, one action waits and is dropped as the oldest when the third waiting one comes.
        player.Play(Beep);
        player.Play(Sound(SpeakerSound.Sweep5fc3), Beep);
        player.Play(first, second, second, second, second);
        player.Play(Beep);
        while (_device.Samples.Count < expected.Length)
        {
            _device.PendingChunks = 3;
            player.Feed();
        }

        // Assert.
        _device.Samples.Take(expected.Length).ShouldBe(expected);
        _device.Samples.Skip(expected.Length).ShouldAllBe(sample => sample == 0);
    }
}
