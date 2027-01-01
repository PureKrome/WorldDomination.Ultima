namespace WorldDomination.Ultima.One.DomainTests.Out.OutCapsTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class PixelsTests
{
    [Fact]
    public void Pixels_GivenTheRightAndLeftCap_ShouldFollowTheGlyphLinesAndEdge()
    {
        // Act.
        var right = OutCaps.Pixels(true);
        var left = OutCaps.Pixels(false);

        // Assert. a3ea: glyph 0x10 in DS:3a72, lines (0,0)-(7,3) and (7,3)-(0,7) in DS:3a70, edge at x = 0 rows 1 to 6.
        right[0].ShouldBe(OutCapRole.Bright);
        right[3 * 8 + 7].ShouldBe(OutCapRole.Bright);
        right[7 * 8].ShouldBe(OutCapRole.Bright);
        right[2 * 8 + 1].ShouldBe(OutCapRole.Frame);
        right[8 + 0].ShouldBe(OutCapRole.Frame);
        right[7].ShouldBe(OutCapRole.Background);
        // a48c is the mirror image with the edge at x = 7.
        left[7].ShouldBe(OutCapRole.Bright);
        left[3 * 8].ShouldBe(OutCapRole.Bright);
        left[8 + 7].ShouldBe(OutCapRole.Frame);
        left[0].ShouldBe(OutCapRole.Background);
    }
}
