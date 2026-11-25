using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class PcSpeakerQueueTests
{
    private static int Lead => PcSpeakerQueue.SampleRate * PcSpeakerQueue.LeadSilenceMilliseconds / 1000;

    private static int Tail => PcSpeakerQueue.SampleRate * PcSpeakerQueue.TailSilenceMilliseconds / 1000;

    // The pulse runs round down, carrying the fraction into the next run.
    private static int ExpectedSamples(int id)
    {
        double carry = 0;
        int total = Lead + Tail;
        foreach (var pulse in OutSounds.Pulses(id))
        {
            carry += pulse.Loops * OutSounds.LoopSeconds * PcSpeakerQueue.SampleRate;
            int count = (int)carry;
            carry -= count;
            total += count;
        }

        return total;
    }

    private static short[] Drain(PcSpeakerQueue queue)
    {
        var samples = new List<short>();
        var chunk = new short[4096];
        while (queue.NextSoundSamples > 0)
        {
            int read = queue.ReadSamples(chunk);
            samples.AddRange(chunk.Take(read));
        }

        return [.. samples];
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(9)]
    public void Render_EverySound_HasPulseLoopsTimesLoopSecondsTimesRateSamples(int id)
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

    [Fact]
    public void ReadSamples_QueuedSounds_PlayInOrderEachToItsEnd()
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

    [Fact]
    public void Play_ABacklogOfTwo_DropsTheOldestWaitingSound()
    {
        // Arrange. Sound 0 starts playing, so it no longer waits.
        var queue = new PcSpeakerQueue();
        queue.Play([0]);
        _ = queue.ReadSamples(new short[10]);

        // Act. 1 and 2 fill the backlog; 3 pushes out 1.
        queue.Play([1, 2, 3]);

        // Assert.
        queue.WaitingCount.ShouldBe(2);
        Drain(queue).ShouldBe([.. queue.Render(0).Skip(10), .. queue.Render(2), .. queue.Render(3)]);
    }

    [Fact]
    public void Play_ATickBehindAWaitingSound_IsSkipped_ButStartsWhenNothingWaits()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();

        // Act.
        queue.Play([PcSpeakerQueue.TickId]);
        queue.WaitingCount.ShouldBe(1);
        queue.Play([PcSpeakerQueue.TickId]);
        queue.Play([2, PcSpeakerQueue.TickId]);

        // Assert. The first tick waited (nothing else did); the later ones found a sound waiting. The 2 queued behind it.
        queue.WaitingCount.ShouldBe(2);
        Drain(queue).ShouldBe([.. queue.Render(PcSpeakerQueue.TickId), .. queue.Render(2)]);
    }

    [Fact]
    public void Play_AnUnknownSoundNumber_IsIgnored()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();

        // Act.
        queue.Play([-1, OutSounds.Count, 7]);

        // Assert.
        queue.WaitingCount.ShouldBe(1);
        queue.Render(7).Length.ShouldBe(ExpectedSamples(7));
    }

    [Fact]
    public void Play_RaisesQueuedOnlyWhenASoundWasAdded()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        int raised = 0;
        queue.Queued += () => raised++;

        // Act.
        queue.Play([]);
        queue.Play([99]);
        queue.Play([4]);

        // Assert.
        raised.ShouldBe(1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(441)]
    [InlineData(5000)]
    public void ReadSamples_AnyChunkSize_GivesTheSameWaveAsOneRead(int chunk)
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
    public void ReadSamples_AnEmptyQueue_FillsTheBufferWithSilenceAndReportsNoSound()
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
    public void ReadSamples_AChunkSpanningTheEndOfASound_PadsTheRestWithSilence()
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

    [Fact]
    public void TryTakeNextSound_TakesTheFirstWaitingSoundWhole_AndItNoLongerWaits()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        queue.Play([2, 3]);

        // Act.
        bool taken = queue.TryTakeNextSound(out var first);
        queue.Play([4, 5]);

        // Assert. The taken sound is out of the backlog, so two more fit behind it without dropping 3.
        taken.ShouldBeTrue();
        first.ShouldBe(queue.Render(2));
        queue.WaitingCount.ShouldBe(2);
        queue.TryTakeNextSound(out var second).ShouldBeTrue();
        second.ShouldBe(queue.Render(4));
    }

    [Fact]
    public void TryTakeNextSound_APartlyReadSound_GivesTheRestAndAnEmptyQueueGivesNothing()
    {
        // Arrange.
        var queue = new PcSpeakerQueue();
        queue.Play([4]);
        _ = queue.ReadSamples(new short[100]);

        // Act.
        bool rest = queue.TryTakeNextSound(out var samples);
        bool none = queue.TryTakeNextSound(out var empty);

        // Assert.
        rest.ShouldBeTrue();
        samples.ShouldBe(queue.Render(4).Skip(100));
        none.ShouldBeFalse();
        empty.ShouldBeEmpty();
    }

    [Fact]
    public void NextSoundSamples_ShowsTheRestOfThePlayingSoundThenTheNextWaitingOne()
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
