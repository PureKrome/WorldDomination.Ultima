namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundQueueTests;

public sealed class ReadTests : SpeakerSoundQueueTestsBase
{
    [Fact]
    public void Read_GivenNothingQueued_ShouldBeSilence()
    {
        // Arrange.

        // Act.
        short[] samples = Read(3);

        // Assert.
        samples.ShouldBe([0, 0, 0]);
    }

    [Fact]
    public void Read_GivenTwoSounds_ShouldPlayEachToItsEndInOrderAcrossAnyChunkSize()
    {
        // Arrange.
        _queue.Add([1, 1, 1]);
        _queue.Add([2, 2]);

        // Act.
        short[][] chunks = [Read(2), Read(2), Read(3)];

        // Assert.
        chunks[0].ShouldBe([1, 1]);
        chunks[1].ShouldBe([1, 2]);
        chunks[2].ShouldBe([2, 0, 0]);
    }
}
