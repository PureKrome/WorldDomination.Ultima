using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class SequenceTests
{
    [Fact]
    public void Sequence_GivenADurationOfOne_ShouldBeOneShortToneOfDivisor0x100()
    {
        // Act: duration 1 is a count of 256.
        var timeline = SpeakerRoutines.Sequence(StartSpeed, 1);

        // Assert.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 26 + (256 * 5))]);
        timeline.TotalInstructions.ShouldBe(1336);
        SpeakerRoutines.Sequence(StartSpeed, 2).Notes.ShouldBe(timeline.Notes);
    }

    [Fact]
    public void Sequence_GivenARest_ShouldSilenceTheSpeakerForItsCountThenProgramTheNextDivisor()
    {
        // Act: a tone (count 256), a rest (count 512), a tone (count 256).
        var timeline = SpeakerRoutines.Sequence(StartSpeed, [(1, 0x100), (2, 0xffff), (1, 0x200)]);

        // Assert: 2 + 7 + (6 + 1,280) + 3 + 7 + 4 = 1,309 sounding; then the stop's 2, the count 2,560, the MOV, the start's 14 = 2,577 of silence;
        // then 2 + 2 + 7 + (5 + 1,280 + 1) + 3 + 4 + 4 = 1,308 sounding.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 1309), new SpeakerNote(false, 0, 2577), new SpeakerNote(true, 0x200, 1308)]);
        timeline.Notes[1].Frequency.ShouldBe(0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Sequence_GivenAnIndexOutsideTheTable_ShouldRefuseIt(int index)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => SpeakerRoutines.Sequence(StartSpeed, index));
    }
}
