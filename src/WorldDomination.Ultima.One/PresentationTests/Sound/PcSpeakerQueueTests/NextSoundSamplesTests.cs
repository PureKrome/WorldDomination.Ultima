namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

public sealed class NextSoundSamplesTests
{
    [Fact]
    public void NextSoundSamples_GivenAPlayingSoundAndAWaitingOne_ShouldShowTheRestOfThePlayingSoundThenTheWaitingOne()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        queue.Play([4, 6]);

        // Act and assert.
        queue.NextSoundSamples.ShouldBe(queue.Render(4).Length);
        _ = queue.ReadSamples(new short[100]);
        queue.NextSoundSamples.ShouldBe(queue.Render(4).Length - 100);
    }
}
