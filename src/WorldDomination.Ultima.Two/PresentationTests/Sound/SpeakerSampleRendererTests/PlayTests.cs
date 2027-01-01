using static WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSampleRendererTests.SpeakerSampleRendererFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSampleRendererTests;

/// <summary>
/// Expected values are worked out by hand from 44,100 samples and 500,000 instructions per second (0.0882 samples per instruction) and a half cycle of
/// <c>divisor / 2 / 1,193,182</c> seconds.
/// </summary>
public sealed class PlayTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)] // the sample at time 0
    [InlineData(5_000, 441)] // exactly 10 ms
    [InlineData(5_001, 442)] // the sample at 10 ms is inside the note
    [InlineData(500_000, 44_100)]
    public void Play_GivenOneNote_ShouldHaveTheSamplesWhoseTimeIsInsideIt(long instructions, int expected)
    {
        // Arrange.
        SpeakerNote note = Tone(0x500, instructions);

        // Act.
        short[] samples = Render(note);

        // Assert.
        samples.Length.ShouldBe(expected);
    }

    [Fact]
    public void Play_GivenManyShortNotes_ShouldNotDrift()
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
    public void Play_GivenTheBeepDivisor_ShouldBeASquareWaveThatStartsHigh()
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
    public void Play_GivenANewDivisor_ShouldKeepThePhaseOfTheWave()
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
    public void Play_GivenANoteCutInPieces_ShouldSoundTheSame()
    {
        // Arrange.
        short[] whole = Render(Tone(0x2f8, 9_600));

        // Act.
        short[] pieces = Render(Tone(0x2f8, 1), Tone(0x2f8, 3_333), Tone(0x2f8, 0), Tone(0x2f8, 6_266));

        // Assert.
        pieces.ShouldBe(whole);
    }

    [Fact]
    public void Play_GivenSilence_ShouldBeZeroAndLetTheNextToneStartHigh()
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
    public void Play_GivenADivisorOfZero_ShouldCountAs65536()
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
    public void Play_GivenANegativeLength_ShouldRefuseIt()
    {
        // Arrange.
        var renderer = new SpeakerSampleRenderer();

        // Act.
        Exception? exception = Record.Exception(() => renderer.Play(Tone(0x500, -1)));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
