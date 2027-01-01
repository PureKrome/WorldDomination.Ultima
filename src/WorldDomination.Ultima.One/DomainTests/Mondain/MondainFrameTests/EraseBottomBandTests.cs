using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests.MondainFrameFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class EraseBottomBandTests
{
    [Fact]
    public void EraseBottomBand_GivenAPaintedFrame_ShouldRemoveTheTitleAndKeepBothEdgeLines()
    {
        // Arrange.
        var screen = Painted();
        Array.Fill(screen, Dirt, 0x9b * MondainFrame.Width + 0x60, 10);

        // Act. 3bf6.
        MondainFrame.EraseBottomBand(screen, Frame, Bright);

        // Assert.
        At(screen, 0x60, 0x9b).ShouldBe(Frame);
        At(screen, 0x60, 0x98).ShouldBe(Bright);
        At(screen, 0x60, 0x9f).ShouldBe(Bright);
        At(screen, 0x60, 0x99).ShouldBe(Frame);
        At(screen, 0x60, 0x9e).ShouldBe(Frame);
    }
}
