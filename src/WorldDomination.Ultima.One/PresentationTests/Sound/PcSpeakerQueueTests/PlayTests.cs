using static WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests.PcSpeakerQueueFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

public sealed class PlayTests
{
    [Fact]
    public void Play_GivenABacklogOfTwo_ShouldDropTheOldestWaitingSound()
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
    public void Play_GivenATickBehindAWaitingSound_ShouldSkipItButStartItWhenNothingWaits()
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
    public void Play_GivenAnUnknownSoundNumber_ShouldIgnoreIt()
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
    public void Play_GivenSoundsAddedOrNot_ShouldRaiseQueuedOnlyWhenASoundWasAdded()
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
}
