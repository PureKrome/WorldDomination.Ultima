namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSampleRendererTests;

internal static class SpeakerSampleRendererFixture
{
    internal const short High = SpeakerSampleRenderer.Amplitude;

    internal const short Low = -SpeakerSampleRenderer.Amplitude;

    internal static readonly SpeakerConditions StartSpeed = new(SoundOff: false, DelayWord: 0);

    internal static short[] Render(params SpeakerNote[] notes)
    {
        var renderer = new SpeakerSampleRenderer();
        foreach (SpeakerNote note in notes)
        {
            renderer.Play(note);
        }

        return renderer.ToArray();
    }

    internal static SpeakerNote Tone(ushort divisor, long instructions) => new(true, divisor, instructions);

    internal static SpeakerNote Silence(long instructions) => new(false, 0, instructions);

    // The lengths of the runs of equal samples.
    internal static List<int> Runs(IEnumerable<short> samples)
    {
        var runs = new List<int>();
        short? last = null;
        foreach (short sample in samples)
        {
            if (sample == last)
            {
                runs[^1]++;
            }
            else
            {
                runs.Add(1);
                last = sample;
            }
        }

        return runs;
    }
}
