using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests.MondainFrameFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class EraseTopBandTests
{
    [Fact]
    public void EraseTopBand_GivenAPaintedFrame_ShouldRemoveTheTitleAndKeepTheBorderLine()
    {
        // Arrange. A title drawn on the border.
        var screen = Painted();
        Array.Fill(screen, Dirt, 2 * MondainFrame.Width + 0x60, 10);

        // Act. 3c46.
        MondainFrame.EraseTopBand(screen, Frame, Bright);

        // Assert.
        At(screen, 0x60, 2).ShouldBe(Frame);
        At(screen, 0x50, 7).ShouldBe(Bright);
        At(screen, 0xd8, 7).ShouldBe(Bright);
        At(screen, 0x4f, 7).ShouldBe(Bright);
        At(screen, 0x60, 8).ShouldBe(Frame);
        At(screen, 0x4f, 8).ShouldBe(Black);
    }
}
