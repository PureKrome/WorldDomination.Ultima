namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

public sealed class TryTakeNextSoundTests
{
    [Fact]
    public void TryTakeNextSound_GivenAWaitingSound_ShouldTakeItWholeAndItShouldNoLongerWait()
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
    public void TryTakeNextSound_GivenAPartlyReadSound_ShouldGiveTheRestAndAnEmptyQueueShouldGiveNothing()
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
}
