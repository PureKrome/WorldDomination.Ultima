using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound;

public sealed class SpeakerSoundQueueTests
{
    private readonly SpeakerSoundQueue _queue = new();

    private short[] Read(int count)
    {
        var buffer = new short[count];
        Array.Fill(buffer, (short)-1); // so that silence has to be written
        _queue.Read(buffer);
        return buffer;
    }

    [Fact]
    public void Read_WithNothingQueued_IsSilence()
    {
        // Arrange.

        // Act.
        short[] samples = Read(3);

        // Assert.
        samples.ShouldBe([0, 0, 0]);
    }

    [Fact]
    public void Read_TwoSounds_PlaysEachToItsEndInOrderAcrossAnyChunkSize()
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

    [Fact]
    public void Add_AFullQueue_DropsTheOldestWaitingSoundAndNotThePlayingOne()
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
    public void Add_WhenAPlayingSoundEnded_LeavesRoomForTheNextWaitingSound()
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
    public void Add_AnEmptySound_TakesNoPlace()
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
