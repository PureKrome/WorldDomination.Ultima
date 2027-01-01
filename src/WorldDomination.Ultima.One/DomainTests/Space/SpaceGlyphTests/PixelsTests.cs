namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceGlyphTests;

public sealed class PixelsTests
{
    [Theory]
    [InlineData(true, 7, 3, SpaceTextColor.Plain)]
    [InlineData(true, 0, 3, SpaceTextColor.Accent)]
    [InlineData(true, 3, 3, SpaceTextColor.Accent)]
    [InlineData(false, 0, 3, SpaceTextColor.Plain)]
    [InlineData(false, 7, 3, SpaceTextColor.Accent)]
    public void Pixels_GivenAWhiteSlantedEdgeOrAnAccentStraightEdge_ShouldHaveTheExpectedColor(bool right, int x, int y, SpaceTextColor color)
    {
        // Act.
        var pixels = SpaceGlyph.Pixels(right);

        // Assert.
        pixels.ShouldContain((x, y, color));
        pixels.Select(pixel => (pixel.X, pixel.Y)).Distinct().Count().ShouldBe(pixels.Count);
    }
}
