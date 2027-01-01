namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundQueueTests;

public sealed class AddTests : SpeakerSoundQueueTestsBase
{
    [Fact]
    public void Add_GivenAFullQueue_ShouldDropTheOldestWaitingSoundAndNotThePlayingOne()
    {
        // Arrange.
        _queue.Add([1, 1]);
        _queue.Add([2]);
        _queue.Add([3]);

        // Act.
        _queue.Add([4]);

        // Assert.
        _queue.WaitingCount.ShouldBe(2);
        Read(5).ShouldBe([1, 1, 3, 4, 0]);
    }

    [Fact]
    public void Add_GivenAPlayingSoundEnded_ShouldLeaveRoomForTheNextWaitingSound()
    {
        // Arrange.
        _queue.Add([1]);
        _queue.Add([2]);
        _queue.Add([3]);
        _ = Read(1);

        // Act.
        _queue.Add([4]);

        // Assert.
        Read(4).ShouldBe([2, 3, 4, 0]);
    }

    [Fact]
    public void Add_GivenAnEmptySound_ShouldTakeNoPlace()
    {
        // Arrange.
        _queue.Add([1]);

        // Act.
        _queue.Add([]);

        // Assert.
        _queue.WaitingCount.ShouldBe(0);
        Read(2).ShouldBe([1, 0]);
    }
}
