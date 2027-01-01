namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundPlayerTests;

public abstract class SpeakerSoundPlayerTestsBase
{
    internal static readonly SpeakerTimeline Beep = Sound(SpeakerSound.Beep);

    private protected readonly FakeDevice _device = new();

    internal static SpeakerTimeline Sound(SpeakerSound sound) => SpeakerRoutines.Play(sound, new SpeakerConditions(SoundOff: false, DelayWord: 0));

    internal sealed class FakeDevice : ISpeakerDevice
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
