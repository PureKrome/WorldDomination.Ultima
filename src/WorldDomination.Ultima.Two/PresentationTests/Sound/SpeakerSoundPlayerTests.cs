using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound;

public sealed class SpeakerSoundPlayerTests
{
    private static readonly SpeakerTimeline Beep = Sound(SpeakerSound.Beep);

    private readonly FakeDevice _device = new();

    [Fact]
    public void Feed_WithoutASound_KeepsTheDeviceRunningOnSilence()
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
    public void Feed_AfterPlay_DeliversTheWholeSoundThenSilence()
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
    public void Play_TheFiveSoundsOfOneAction_AreHeardWholeBehindTwoOtherActions()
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

    [Fact]
    public void Feed_WithoutADevice_StopsAfterOneChunkAndLetsTheSoundPass()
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

    private static SpeakerTimeline Sound(SpeakerSound sound) => SpeakerRoutines.Play(sound, new SpeakerConditions(SoundOff: false, DelayWord: 0));

    private sealed class FakeDevice : ISpeakerDevice
    {
        public bool IsWorking { get; set; } = true;

        public int Attempts { get; private set; }

        public List<short> Samples { get; } = [];

        public int PendingChunks { get; set; }

        public bool TrySubmit(ReadOnlySpan<short> samples)
        {
            Attempts++;
            if (!IsWorking)
            {
                return false;
            }

            Samples.AddRange(samples);
            PendingChunks++;
            return true;
        }
    }
}
