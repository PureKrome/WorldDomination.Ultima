using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerTimelineTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class PlayToTests
{
    [Fact]
    public void PlayTo_GivenARecordingSink_ShouldPlayEveryNoteInOrder()
    {
        // Arrange.
        var sink = new RecordingSink();
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5e83, StartSpeed);

        // Act.
        timeline.PlayTo(sink);

        // Assert.
        sink.Notes.ShouldBe(timeline.Notes);
        timeline.NotesMicroseconds.ShouldBe(timeline.Notes.Sum(note => note.Microseconds));
        Should.Throw<ArgumentNullException>(() => timeline.PlayTo(null!));
    }
}
