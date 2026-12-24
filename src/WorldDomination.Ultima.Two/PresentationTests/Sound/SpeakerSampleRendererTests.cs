using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound;

/// <summary>
/// Expected values are worked out by hand from 44,100 samples and 500,000 instructions per second (0.0882 samples per instruction) and a half cycle of
/// <c>divisor / 2 / 1,193,182</c> seconds.
/// </summary>
public sealed class SpeakerSampleRendererTests
{
    private const short High = SpeakerSampleRenderer.Amplitude;
    private const short Low = -SpeakerSampleRenderer.Amplitude;

    private static readonly SpeakerConditions StartSpeed = new(SoundOff: false, DelayWord: 0);

    private static short[] Render(params SpeakerNote[] notes)
    {
        var renderer = new SpeakerSampleRenderer();
        foreach (SpeakerNote note in notes)
        {
            renderer.Play(note);
        }

        return renderer.ToArray();
    }

    private static SpeakerNote Tone(ushort divisor, long instructions) => new(true, divisor, instructions);

    private static SpeakerNote Silence(long instructions) => new(false, 0, instructions);

    // The lengths of the runs of equal samples.
    private static List<int> Runs(IEnumerable<short> samples)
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

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)] // the sample at time 0
    [InlineData(5_000, 441)] // exactly 10 ms
    [InlineData(5_001, 442)] // the sample at 10 ms is inside the note
    [InlineData(500_000, 44_100)]
    public void Play_OneNote_HasTheSamplesWhoseTimeIsInsideIt(long instructions, int expected)
    {
        // Arrange.
        SpeakerNote note = Tone(0x500, instructions);

        // Act.
        short[] samples = Render(note);

        // Assert.
        samples.Length.ShouldBe(expected);
    }

    [Fact]
    public void Play_ManyShortNotes_DoNotDrift()
    {
        // Arrange. 35 instructions are 70 us or 3.087 samples: the notes begin at samples 0, 3.087, 6.174 and 9.261, so they get 4, 3 and 3 samples.
        var renderer = new SpeakerSampleRenderer();
        var lengths = new List<int>();

        // Act.
        for (int i = 0; i < 1_000; i++)
        {
            renderer.Play(Tone(0x200, 35));
            lengths.Add(renderer.ToArray().Length);
        }

        // Assert. 35,000 instructions are exactly 3,087 samples.
        lengths[..3].ShouldBe([4, 7, 10]);
        lengths[^1].ShouldBe(3_087);
    }

    [Fact]
    public void Play_TheBeepDivisor_IsASquareWaveThatStartsHigh()
    {
        // Arrange. Half a cycle of 0x500 is 640 / 1,193,182 s = 23.654 samples, so the wave turns at 23.654, 47.309 and 70.963.
        SpeakerNote note = Tone(0x500, 5_000);

        // Act.
        short[] samples = Render(note);

        // Assert.
        Runs(samples)[..3].ShouldBe([24, 24, 23]);
        samples[0].ShouldBe(High);
        samples[24].ShouldBe(Low);
        samples[48].ShouldBe(High);
    }

    [Fact]
    public void Play_ANewDivisor_KeepsThePhaseOfTheWave()
    {
        // Arrange. 134 instructions are 11.819 samples, 0.2498 of a cycle of 0x500. The 0.2502 left of the high half takes 23.671 samples at 0xa00, so the wave turns at 35.490.
        SpeakerNote first = Tone(0x500, 134);
        SpeakerNote second = Tone(0xa00, 5_000);

        // Act.
        short[] samples = Render(first, second);

        // Assert.
        Runs(samples)[0].ShouldBe(36);
    }

    [Fact]
    public void Play_ANoteCutInPieces_SoundsTheSame()
    {
        // Arrange.
        short[] whole = Render(Tone(0x2f8, 9_600));

        // Act.
        short[] pieces = Render(Tone(0x2f8, 1), Tone(0x2f8, 3_333), Tone(0x2f8, 0), Tone(0x2f8, 6_266));

        // Assert.
        pieces.ShouldBe(whole);
    }

    [Fact]
    public void Play_Silence_IsZeroAndTheNextToneStartsHigh()
    {
        // Arrange. 4,762 instructions are 420.008 samples or 17.8 half cycles, so the first tone ends in the low half.
        SpeakerNote tone = Tone(0x500, 4_762);

        // Act.
        short[] samples = Render(tone, Silence(5_238), Tone(0x500, 5_000));

        // Assert. The first tone has 421 samples; the silence ends at 10,000 instructions, exactly 882 samples.
        samples.Length.ShouldBe(1_323);
        samples[420].ShouldBe(Low);
        samples[421..882].ShouldAllBe(sample => sample == 0);
        Runs(samples[882..])[0].ShouldBe(24);
        samples[882].ShouldBe(High);
    }

    [Fact]
    public void Play_ADivisorOfZero_CountsAs65536()
    {
        // Arrange. Half a cycle is 32,768 / 1,193,182 s = 1,211.1 samples.
        SpeakerNote note = Tone(0, 25_000);

        // Act.
        short[] samples = Render(note);

        // Assert.
        Runs(samples).ShouldBe([1_212, 2_205 - 1_212]);
        samples[0].ShouldBe(High);
    }

    [Fact]
    public void Play_ANegativeLength_IsRefused()
    {
        // Arrange.
        var renderer = new SpeakerSampleRenderer();

        // Act.
        Exception? exception = Record.Exception(() => renderer.Play(Tone(0x500, -1)));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(SpeakerSound.Beep, 7_227)] // 81,959 busy instructions less 20 before the gate goes on and 6 after it goes off: 81,933, 7,226.5 samples
    [InlineData(SpeakerSound.Sweep5ed7, 11_067)] // 125,517 less 36 and 13: 125,468, 11,066.3 samples
    public void Render_ASound_HasTheSamplesFromGateOnToGateOff(SpeakerSound sound, int expected)
    {
        // Arrange.
        SpeakerTimeline timeline = SpeakerRoutines.Play(sound, StartSpeed);

        // Act.
        short[] samples = SpeakerSampleRenderer.Render(timeline);

        // Assert.
        samples.Length.ShouldBe(expected);
        samples.ShouldAllBe(sample => sample == High || sample == Low);
    }

    [Fact]
    public void Render_WithTheSoundOff_IsEmpty()
    {
        // Arrange.
        SpeakerTimeline timeline = SpeakerRoutines.Play(SpeakerSound.Beep, StartSpeed with { SoundOff = true });

        // Act.
        short[] samples = SpeakerSampleRenderer.Render(timeline);

        // Assert.
        samples.ShouldBeEmpty();
    }
}
