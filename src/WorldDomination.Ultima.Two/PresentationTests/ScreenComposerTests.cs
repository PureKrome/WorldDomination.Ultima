using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class ScreenComposerTests
{
    private readonly ScreenComposer _composer = new();
    private readonly CgaVideo _video = new();

    [Fact]
    public void Compose_TextModeCell_UsesTheAttributeForeAndBackground()
    {
        // Arrange.
        var text = new TextScreen { Attribute = 0x1e }; // Yellow on blue.
        text.SetCursor(2, 3);
        text.PutChar((byte)'I');

        // Act.
        _composer.Compose(DisplayMode.Text, text, _video);

        // Assert: the cell's corner is the blue background, and the glyph inks some pixels yellow.
        int left = 2 * 8, top = 3 * 8;
        _composer.Pixels[(top * 320) + left].ShouldBe(CgaColors.Text[1]);
        CellPixels(left, top).ShouldContain(CgaColors.Text[14]);
    }

    [Fact]
    public void Compose_TextModeEmptyCell_IsBlack()
    {
        // Act.
        _composer.Compose(DisplayMode.Text, new TextScreen(), _video);

        // Assert.
        _composer.Pixels.ShouldAllBe(pixel => pixel == CgaColors.Text[0]);
    }

    [Fact]
    public void Compose_CgaMode_ShowsThePictureThroughThePalette()
    {
        // Arrange.
        var file = new byte[CgaVideo.MemorySize];
        file[0] = 0b0001_1011;
        _video.LoadPicture(file);

        // Act.
        _composer.Compose(DisplayMode.Cga, new TextScreen(), _video);

        // Assert.
        _composer.Pixels[0].ShouldBe(CgaColors.Palette1[0]);
        _composer.Pixels[1].ShouldBe(CgaColors.Palette1[1]);
        _composer.Pixels[2].ShouldBe(CgaColors.Palette1[2]);
        _composer.Pixels[3].ShouldBe(CgaColors.Palette1[3]);
    }

    [Fact]
    public void Compose_CgaModeText_DrawsOnlyInkAndKeepsThePictureBehindIt()
    {
        // Arrange.
        var file = new byte[CgaVideo.MemorySize];
        Array.Fill(file, (byte)0x55); // Every pixel colour 1.
        _video.LoadPicture(file);
        var text = new TextScreen();
        text.SetCursor(0, 0);
        text.PutChar((byte)'I');

        // Act.
        _composer.Compose(DisplayMode.Cga, text, _video);

        // Assert: white ink (colour 3) in the cell, the picture's colour 1 elsewhere in it.
        var cell = CellPixels(0, 0);
        cell.ShouldContain(CgaColors.Palette1[3]);
        cell.ShouldContain(CgaColors.Palette1[1]);
    }

    [Fact]
    public void Compose_NumberAttributeOverAPicture_InksInTheBackgroundColour()
    {
        // Arrange: 0x70 is the grey-background number colour, whose graphics colour is 0 (0x70 and 3).
        var text = new TextScreen { Attribute = TextScreen.NumberAttribute };
        text.PutChar((byte)'8');

        // Act.
        _composer.Compose(DisplayMode.Cga, text, _video);

        // Assert.
        CellPixels(0, 0).ShouldAllBe(pixel => pixel == CgaColors.Palette1[0]);
    }

    [Fact]
    public void Compose_BellCharacter_DrawsTheBulletOfTheBiosFont()
    {
        // Arrange.
        var text = new TextScreen();
        text.PutChar(0x07);

        // Act.
        _composer.Compose(DisplayMode.Text, text, _video);

        // Assert: the bullet is rows 2 to 5 of the cell, columns 3 to 4 and wider in the middle rows.
        _composer.Pixels[(3 * 320) + 3].ShouldBe(CgaColors.Text[15]);
        _composer.Pixels[(3 * 320) + 0].ShouldBe(CgaColors.Text[0]);
    }

    [Fact]
    public void Compose_ADescenderBelowTheCell_IsNotPaintedOverByTheNextRowsBackground()
    {
        // Arrange: 'g' reaches below its cell in the Consolas masks; the row under it has a blue background.
        var text = new TextScreen();
        text.SetCursor(0, 0);
        text.PutChar((byte)'g');
        text.Attribute = 0x1f;
        text.SetCursor(0, 1);
        text.PutChar((byte)' ');

        // Act.
        _composer.Compose(DisplayMode.Text, text, _video);

        // Assert: a white pixel exists in the row below the first cell (pixel rows 8 to 10), drawn after the blue was filled.
        Enumerable.Range(8, 3).SelectMany(y => Enumerable.Range(0, 8).Select(x => _composer.Pixels[(y * 320) + x])).ShouldContain(CgaColors.Text[15]);
    }

    private List<int> CellPixels(int left, int top) =>
        [.. Enumerable.Range(top, 8).SelectMany(y => Enumerable.Range(left, 8).Select(x => _composer.Pixels[(y * 320) + x]))];
}
