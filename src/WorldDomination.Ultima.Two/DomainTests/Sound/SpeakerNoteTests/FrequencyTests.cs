namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerNoteTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class FrequencyTests
{
    [Fact]
    public void Frequency_GivenASilentNote_ShouldBeZero()
    {
        new SpeakerNote(false, 0, 100).Frequency.ShouldBe(0);
    }
}
