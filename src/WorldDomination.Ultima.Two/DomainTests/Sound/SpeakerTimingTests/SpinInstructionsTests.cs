namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerTimingTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class SpinInstructionsTests
{
    [Fact]
    public void SpinInstructions_GivenACountOfZero_ShouldRunAFullTurn()
    {
        SpeakerTiming.SpinInstructions(0, 0).ShouldBe(65536L * 5);
        SpeakerTiming.SpinInstructions(10, 2).ShouldBe(10L * 9);
    }
}
