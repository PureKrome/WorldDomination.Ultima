using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainCapsTests.MondainFurnitureFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainCapsTests;

/// <summary>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</summary>
public sealed class PixelsTests
{
    [Fact]
    public void Pixels_GivenTheRightCap_ShouldBeTheGlyphWithTheTwoLinesAndTheEdgeOverdrawn()
    {
        // Arrange and act. 33f3: character 0x10 in the frame colour, lines (0,0)-(7,3) and (7,3)-(0,7), edge x = 0.
        string picture = Picture(MondainCaps.Pixels(right: true));

        // Assert.
        picture.ShouldBe(
            "BB......\n" +
            "FFBB....\n" +
            "FFFFBB..\n" +
            "FFFFFFBB\n" +
            "FFFFFBB.\n" +
            "FFFBB...\n" +
            "FBB.....\n" +
            "B.......\n");
    }

    [Fact]
    public void Pixels_GivenTheLeftCap_ShouldHaveItsEdgeOnTheRightAndStartTheLinesThere()
    {
        // Arrange and act. 3495: character 0x11, lines (7,0)-(0,3) and (0,3)-(7,7), edge x = 7.
        var cap = MondainCaps.Pixels(right: false);

        // Assert.
        cap[0 * 8 + 7].ShouldBe(MondainCapRole.Bright);
        cap[3 * 8 + 0].ShouldBe(MondainCapRole.Bright);
        cap[7 * 8 + 7].ShouldBe(MondainCapRole.Bright);
        Enumerable.Range(1, 6).Select(row => cap[row * 8 + 7]).ShouldAllBe(role => role == MondainCapRole.Frame);
    }
}
