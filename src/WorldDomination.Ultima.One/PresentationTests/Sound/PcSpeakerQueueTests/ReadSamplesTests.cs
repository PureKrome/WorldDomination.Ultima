using static WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests.PcSpeakerQueueFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

public sealed class ReadSamplesTests
{
    [Fact]
    public void ReadSamples_GivenQueuedSounds_ShouldPlayInOrderEachToItsEnd()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        queue.Play([1, 2]);

        // Act.
        var samples = Drain(queue);

        // Assert.
        samples.ShouldBe([.. queue.Render(1), .. queue.Render(2)]);
        queue.WaitingCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(441)]
    [InlineData(5000)]
    public void ReadSamples_GivenAnyChunkSize_ShouldGiveTheSameWaveAsOneRead(int chunk)
    {
        // Arrange. Short chunks of a dynamic sound instance cut sounds anywhere, even inside a pulse run.
        var whole = new PcSpeakerQueue();
        whole.Play([3, 5]);
        var expected = new short[whole.Render(3).Length + whole.Render(5).Length];
        _ = whole.ReadSamples(expected);
        var chunked = new PcSpeakerQueue();
        chunked.Play([3, 5]);
        var actual = new List<short>();
        var buffer = new short[chunk];

        // Act.
        while (chunked.NextSoundSamples > 0)
        {
            int read = chunked.ReadSamples(buffer);
            actual.AddRange(buffer.Take(read));
        }

        // Assert.
        actual.ShouldBe(expected);
    }

    [Fact]
    public void ReadSamples_GivenAnEmptyQueue_ShouldFillTheBufferWithSilenceAndReportNoSound()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        var buffer = new short[64];
        Array.Fill(buffer, (short)5);

        // Act.
        int read = queue.ReadSamples(buffer);

        // Assert.
        read.ShouldBe(0);
        buffer.ShouldAllBe(s => s == 0);
    }

    [Fact]
    public void ReadSamples_GivenAChunkSpanningTheEndOfASound_ShouldPadTheRestWithSilence()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        queue.Play([4]);
        int length = queue.Render(4).Length;
        var buffer = new short[length + 10];

        // Act.
        int read = queue.ReadSamples(buffer);

        // Assert.
        read.ShouldBe(length);
        queue.NextSoundSamples.ShouldBe(0);
    }
}
