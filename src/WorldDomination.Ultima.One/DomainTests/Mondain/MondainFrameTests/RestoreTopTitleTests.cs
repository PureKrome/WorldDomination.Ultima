using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests.MondainFrameFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class RestoreTopTitleTests
{
    [Fact]
    public void RestoreTopTitle_GivenAPaintedFrame_ShouldPutTheBorderBackUnderTheReadyTitle()
    {
        // Arrange. Ready erased the whole band and drew its title.
        var screen = Painted();
        MondainFrame.EraseTopBand(screen, Frame, Bright);
        Array.Fill(screen, Dirt, 2 * MondainFrame.Width + 0x80, 0x30);

        // Act. 41cf.
        MondainFrame.RestoreTopTitle(screen, Frame, Bright);

        // Assert. The restored span equals the original border and the rest of the band is untouched.
        var original = Painted();
        for (int y = 0; y <= 7; y++)
        {
            for (int x = MondainFrame.ReadyLeft; x <= MondainFrame.ReadyRight; x++)
            {
                At(screen, x, y).ShouldBe(At(original, x, y));
            }
        }

        At(screen, 0x7e, 8).ShouldBe(Frame);
    }
}
