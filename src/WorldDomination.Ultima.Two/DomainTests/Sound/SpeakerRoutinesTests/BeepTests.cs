using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class BeepTests
{
    [Fact]
    public void Beep_GivenTheStartSpeed_ShouldBeOneToneOfDivisor0x500()
    {
        // Act.
        var timeline = SpeakerRoutines.Beep(StartSpeed);

        // Assert: from the gate on to the gate off 13 + 0x4000 x 5 instructions; the whole call adds 26 more.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x500, 13 + (0x4000 * 5))]);
        timeline.TotalInstructions.ShouldBe(39 + (0x4000 * 5));
        timeline.Notes[0].Frequency.ShouldBe(932.17, 0.01);
        timeline.Notes[0].Microseconds.ShouldBe(163_866);
    }

    [Fact]
    public void Beep_GivenASlowerSpeed_ShouldSpinLonger()
    {
        // Arrange: [58c] = 3 makes four inner passes, 11 instructions per count.
        var timeline = SpeakerRoutines.Beep(new SpeakerConditions(false, 3));

        // Assert.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x500, 13 + (0x4000 * 11))]);
    }
}
