namespace WorldDomination.Ultima.Two.PresentationTests.Video.ConsolasGlyphSourceTests;

public sealed class MaskTests
{
    [Fact]
    public void Mask_GivenAnExclamationMark_ShouldMatchThePinnedGlyph()
    {
        // Act.
        var mask = ConsolasGlyphSource.Mask('!', out int top);

        // Assert.
        top.ShouldBe(-3);
        mask.ToArray().ShouldBe([0x00, 0x00, 0x00, 0x10, 0x10, 0x10, 0x10, 0x10, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00]);
    }

    [Fact]
    public void Mask_GivenACapitalA_ShouldMatchThePinnedGlyph()
    {
        // Act.
        var mask = ConsolasGlyphSource.Mask('A', out _);

        // Assert.
        mask.ToArray().ShouldBe([0x00, 0x00, 0x00, 0x00, 0x10, 0x28, 0x28, 0x44, 0x7c, 0x44, 0x00, 0x00, 0x00, 0x00]);
    }

    [Theory]
    [InlineData(' ')]
    [InlineData('\u007f')]
    [InlineData('\u00e9')]
    public void Mask_GivenASpaceOrAnOutOfRangeCharacter_ShouldHaveNoInk(char character)
    {
        // Act.
        var mask = ConsolasGlyphSource.Mask(character, out _);

        // Assert.
        mask.IsEmpty.ShouldBeTrue();
    }
}
