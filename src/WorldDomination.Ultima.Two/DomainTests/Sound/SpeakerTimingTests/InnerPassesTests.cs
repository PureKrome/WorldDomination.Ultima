namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerTimingTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class InnerPassesTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 4)]
    [InlineData(0x7fff, 0x8000)]
    [InlineData(0x8000, 0x8001)]
    [InlineData(0x8001, 1)]
    [InlineData(0xffff, 1)]
    public void InnerPasses_GivenADecrementedWord_ShouldFollowItsSign(int word, int expected)
    {
        SpeakerTiming.InnerPasses((ushort)word).ShouldBe(expected);
    }
}
