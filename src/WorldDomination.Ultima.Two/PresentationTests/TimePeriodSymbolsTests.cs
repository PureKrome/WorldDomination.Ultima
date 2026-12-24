using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class TimePeriodSymbolsTests
{
    [Fact]
    public void Mask_FiveSymbolsOfEightRowsEachWithInkAndAllDifferent()
    {
        // Act.
        var masks = Enumerable.Range(1, 5).Select(code => TimePeriodSymbols.Mask((byte)code).ToArray()).ToList();

        // Assert.
        masks.ShouldAllBe(mask => mask.Length == 8 && mask.Any(row => row != 0));
        masks.Select(mask => Convert.ToHexString(mask)).Distinct().Count().ShouldBe(5);
        masks.ShouldAllBe(mask => mask.All(row => (row & 1) == 0)); // The last column is a gap, so symbol and name do not touch.
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(0x41)]
    public void Mask_NotASymbolCode_IsEmpty(byte code)
    {
        TimePeriodSymbols.Mask(code).IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void ScreenFont_SymbolCode_DrawsTheSymbolAtTheTopOfTheCell()
    {
        // Act.
        var glyph = ScreenFont.Glyph(TimePeriodSymbols.FirstCode, out int top);

        // Assert.
        top.ShouldBe(0);
        glyph.ToArray().ShouldBe(TimePeriodSymbols.Mask(TimePeriodSymbols.FirstCode).ToArray());
    }

    [Fact]
    public void RowText_KnownIsSymbolAndName_UnknownIsAQuestionMark()
    {
        TimePeriodSymbols.RowText(4, known: true).ShouldBe("\u0005AFTERMATH");
        TimePeriodSymbols.RowText(4, known: false).ShouldBe("?");
        TimePeriodSymbols.Names.Max(name => name.Length).ShouldBeLessThanOrEqualTo(TextScreen.Columns - 31);
    }

    [Fact]
    public void Parse_ReadsBitsLeftToRight()
    {
        // Arrange: the first row of the first symbol is "#.......", the rest blank, and four more blank symbols.
        string text = "; comment\n#.......\n" + string.Join('\n', Enumerable.Repeat("........", 39));

        // Act.
        var masks = TimePeriodSymbols.Parse(text);

        // Assert.
        masks.Length.ShouldBe(5);
        masks[0][0].ShouldBe((byte)0x80);
        masks[4][7].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData("........")]
    public void Parse_WrongShape_Throws(string row)
    {
        Should.Throw<InvalidDataException>(() => TimePeriodSymbols.Parse(row));
        Should.Throw<InvalidDataException>(() => TimePeriodSymbols.Parse(string.Join('\n', Enumerable.Repeat("........x", 40))));
    }
}
