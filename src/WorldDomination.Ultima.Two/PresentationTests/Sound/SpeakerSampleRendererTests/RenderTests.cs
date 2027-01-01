using static WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSampleRendererTests.SpeakerSampleRendererFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSampleRendererTests;

/// <summary>
/// Expected values are worked out by hand from 44,100 samples and 500,000 instructions per second (0.0882 samples per instruction) and a half cycle of
/// <c>divisor / 2 / 1,193,182</c> seconds.
/// </summary>
public sealed class RenderTests
{
    [Theory]
    [InlineData(SpeakerSound.Beep, 7_227)] // 81,959 busy instructions less 20 before the gate goes on and 6 after it goes off: 81,933, 7,226.5 samples
    [InlineData(SpeakerSound.Sweep5ed7, 11_067)] // 125,517 less 36 and 13: 125,468, 11,066.3 samples
    public void Render_GivenASound_ShouldHaveTheSamplesFromGateOnToGateOff(SpeakerSound sound, int expected)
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
    public void Render_GivenTheSoundIsOff_ShouldBeEmpty()
    {
        // Arrange.
        SpeakerTimeline timeline = SpeakerRoutines.Play(SpeakerSound.Beep, StartSpeed with { SoundOff = true });

        // Act.
        short[] samples = SpeakerSampleRenderer.Render(timeline);

        // Assert.
        samples.ShouldBeEmpty();
    }
}
