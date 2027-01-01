using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class ToneSweepTests
{
    [Fact]
    public void ToneSweep_GivenADwellOfOne_ShouldCountAsAFullTurn()
    {
        // Act: the dwell is halved to 0, and a count of 0 runs 65,536 passes.
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 1, 1, 1);

        // Assert: one note, the lead merged with the one step; 14 + 65,536 x 5 + 7.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 14 + (65536 * 5) + 7)]);
    }

    [Fact]
    public void ToneSweep_GivenAStepOfZero_ShouldHoldTheEndDivisor()
    {
        // Act: 0 - 0 is not negative, so the sweep falls from the end by 0 and never leaves it; the notes still stop after three steps.
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 0, 3, 4);

        // Assert: the lead at 0x100 (16 instructions), then three steps of 2 x 5 + 15, 15 and 7 merged.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 16), new SpeakerNote(true, 0x200, 25 + 25 + 17)]);
    }

    [Fact]
    public void ToneSweep_GivenACountOfZero_ShouldRun65536Notes()
    {
        // Act: the count of steps is decremented before the test, so 0 wraps (no hang).
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 0, 0, 2);

        // Assert: the lead, then one merged note at the end divisor of 65,536 steps (spin 1 x 5): 15 each, the last 5 + 7.
        timeline.Notes.Count.ShouldBe(2);
        timeline.Notes[1].ShouldBe(new SpeakerNote(true, 0x200, (65535L * 20) + 12));
    }
}
