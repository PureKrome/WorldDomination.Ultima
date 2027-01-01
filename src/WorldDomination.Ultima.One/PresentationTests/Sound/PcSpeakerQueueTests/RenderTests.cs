using static WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests.PcSpeakerQueueFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

public sealed class RenderTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(9)]
    public void Render_GivenEverySound_ShouldHavePulseLoopsTimesLoopSecondsTimesRateSamples(int id)
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        double exact = OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * PcSpeakerQueue.SampleRate;

        // Act.
        var samples = queue.Render(id);

        // Assert. Within one sample per pulse of the exact length, plus the silent lead and tail.
        samples.Length.ShouldBe(ExpectedSamples(id));
        Math.Abs(samples.Length - Lead - Tail - exact).ShouldBeLessThanOrEqualTo(OutSounds.Pulses(id).Count);
        samples.Take(Lead).ShouldAllBe(s => s == 0);
        samples.TakeLast(Tail).ShouldAllBe(s => s == 0);
        samples.Where(s => s != 0).ShouldAllBe(s => s == PcSpeakerQueue.Amplitude || s == -PcSpeakerQueue.Amplitude);
        queue.Render(id).ShouldBeSameAs(samples);
    }
}
