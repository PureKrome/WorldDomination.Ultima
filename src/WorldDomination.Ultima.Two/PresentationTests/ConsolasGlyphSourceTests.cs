using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class ConsolasGlyphSourceTests
{
    [Fact]
    public void Mask_ExclamationMark_IsPinned()
    {
        // Act.
        var mask = ConsolasGlyphSource.Mask('!', out int top);

        // Assert.
        top.ShouldBe(-3);
        mask.ToArray().ShouldBe([0x00, 0x00, 0x00, 0x10, 0x10, 0x10, 0x10, 0x10, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00]);
    }

    [Fact]
    public void Mask_CapitalA_IsPinned()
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
    public void Mask_SpaceOrOutOfRange_HasNoInk(char character)
    {
        // Act.
        var mask = ConsolasGlyphSource.Mask(character, out _);

        // Assert.
        mask.IsEmpty.ShouldBeTrue();
    }
}
