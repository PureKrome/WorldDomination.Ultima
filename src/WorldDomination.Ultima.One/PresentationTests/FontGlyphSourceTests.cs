using System.Globalization;
using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class FontGlyphSourceTests
{
    private static readonly FontGlyphSource Glyphs = new();

    [Fact]
    public void PrintableCp437MasksMatchTheSnapshot()
    {
        // The snapshot is the pixels Cascadia Mono 2407.24 rasterises to; no OS font is involved, so it is the same on every OS.
        // Set ULTIMA_WRITE_GLYPH_SNAPSHOT to a path to regenerate it after changing the rasterising parameters.
        string actual = Snapshot();
        string? path = Environment.GetEnvironmentVariable("ULTIMA_WRITE_GLYPH_SNAPSHOT");
        if (!string.IsNullOrEmpty(path))
        {
            File.WriteAllText(path, actual);
        }

        using var stream = typeof(FontGlyphSourceTests).Assembly.GetManifestResourceStream("GlyphMasks.txt")!;
        string expected = new StreamReader(stream).ReadToEnd();
        actual.ReplaceLineEndings("\n").ShouldBe(expected.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void ThePrintableSetHoldsAsciiAndCp437High() =>
        FontGlyphSource.PrintableCp437.Count().ShouldBe(95 + 128);

    [Fact]
    public void EveryMaskIsEightRowsFromTopZeroOrEmpty()
    {
        foreach (char character in FontGlyphSource.PrintableCp437)
        {
            int length = Glyphs.GetMask(character, out int top).Length;
            top.ShouldBe(0);
            (length is 0 or 8).ShouldBeTrue($"U+{(int)character:X4}");
        }
    }

    [Theory]
    [InlineData('►', true)]
    [InlineData('◄', false)]
    public void ArrowsComeFromTheIbmBitmaps(char arrow, bool pointRight)
    {
        var mask = Glyphs.GetMask(arrow, out int top);

        top.ShouldBe(0);
        mask.ToArray().ShouldBe(SpaceGlyph.Bitmap(pointRight).ToArray());
        mask.ToArray().ShouldBe(pointRight
            ? [0x80, 0xe0, 0xf8, 0xfe, 0xf8, 0xe0, 0x80, 0x00]
            : [0x02, 0x0e, 0x3e, 0xfe, 0x3e, 0x0e, 0x02, 0x00]);
    }

    [Fact]
    public void ASpaceAndAGlyphTheFontLacksHaveNoInk()
    {
        Glyphs.GetMask(' ', out _).Length.ShouldBe(0);
        Glyphs.GetMask('中', out _).Length.ShouldBe(0);
    }

    [Fact]
    public void TheHyphenKeepsItsInk() => Glyphs.GetMask('-', out _).ToArray().ShouldContain((byte)0x3c);

    [Fact]
    public void ACharacterOutsideTheSetIsRasterisedOnceAndCached()
    {
        var first = Glyphs.GetMask('Ā', out int top).ToArray();
        var second = Glyphs.GetMask('Ā', out _).ToArray();

        top.ShouldBe(0);
        first.Length.ShouldBe(8);
        second.ShouldBe(first);
    }

    [Fact]
    public void CapitalAIsDrawnInTheTopSixRows()
    {
        var mask = Glyphs.GetMask('A', out _).ToArray();

        mask[..6].ShouldAllBe(row => row != 0);
        mask[6..].ShouldAllBe(row => row == 0);
    }

    private static string Snapshot() =>
        string.Concat(FontGlyphSource.PrintableCp437.Select(character =>
            $"U+{(int)character:X4} {Convert.ToHexString(Glyphs.GetMask(character, out _))}\n"));
}
