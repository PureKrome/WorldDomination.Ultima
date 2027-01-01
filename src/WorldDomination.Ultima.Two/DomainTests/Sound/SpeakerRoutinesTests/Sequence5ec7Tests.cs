using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class Sequence5ec7Tests
{
    [Fact]
    public void Sequence5ec7_GivenTheStartSpeed_ShouldBeOneToneOfDivisor0x4000()
    {
        // Act.
        var timeline = SpeakerRoutines.Sequence5ec7(StartSpeed);

        // Assert: count 5 x 256 = 1280 passes of 5; 26 instructions around it while sounding; 63 around the whole call.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x4000, 26 + (1280 * 5))]);
        timeline.TotalInstructions.ShouldBe(6463);
        timeline.Notes[0].Frequency.ShouldBe(72.82, 0.01);
    }
}
