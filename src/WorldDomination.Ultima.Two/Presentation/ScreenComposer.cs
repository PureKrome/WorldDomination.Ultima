using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// Turns the game's screen state into one 320 x 200 frame of opaque ARGB pixels. In BIOS text mode 1 every cell is an 8 x 8 character with the attribute's foreground (low nibble) and
/// background (bits 4 to 6). In CGA mode 4 the picture in video memory is shown with the text over it: INT 10h <c>AH=9</c> in a graphics mode draws only the glyph's ink, in colour
/// <c>attribute and 3</c>, and leaves the picture behind it (<c>put_char</c>, <c>5003</c>).
/// </summary>
public sealed class ScreenComposer
{
    /// <summary>Frame width.</summary>
    public const int Width = CgaVideo.Width;

    /// <summary>Frame height.</summary>
    public const int Height = CgaVideo.Height;

    private const int GraphicsColourMask = 3;
    private const int ForegroundMask = 0x0f;
    private const int BackgroundShift = 4;
    private const int BackgroundMask = 7;

    /// <summary>The last composed frame, row by row, opaque ARGB.</summary>
    public int[] Pixels { get; } = new int[Width * Height];

    /// <summary>Composes a frame.</summary>
    /// <param name="mode">The video mode.</param>
    /// <param name="text">The text cells.</param>
    /// <param name="video">The CGA video memory; read only in <see cref="DisplayMode.Cga"/>.</param>
    public void Compose(DisplayMode mode, TextScreen text, CgaVideo video)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(video);
        if (mode == DisplayMode.Cga)
        {
            DrawPicture(video);
        }
        else
        {
            DrawBackgrounds(text);
        }

        DrawInk(mode, text);
    }

    private void DrawPicture(CgaVideo video)
    {
        var palette = CgaColors.Palette1;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Pixels[(y * Width) + x] = palette[video.PixelAt(x, y)];
            }
        }
    }

    private void DrawBackgrounds(TextScreen text)
    {
        for (int row = 0; row < TextScreen.Rows; row++)
        {
            for (int column = 0; column < TextScreen.Columns; column++)
            {
                int colour = CgaColors.Text[(text.AttributeAt(column, row) >> BackgroundShift) & BackgroundMask];
                for (int y = 0; y < ScreenFont.CellSize; y++)
                {
                    Pixels.AsSpan(((row * ScreenFont.CellSize) + y) * Width + (column * ScreenFont.CellSize), ScreenFont.CellSize).Fill(colour);
                }
            }
        }
    }

    // Ink is drawn after every background so a descender that reaches into the next row is not painted over.
    private void DrawInk(DisplayMode mode, TextScreen text)
    {
        for (int row = 0; row < TextScreen.Rows; row++)
        {
            for (int column = 0; column < TextScreen.Columns; column++)
            {
                byte code = text.CharacterAt(column, row);
                if (code == 0)
                {
                    continue;
                }

                byte attribute = text.AttributeAt(column, row);
                int colour = mode == DisplayMode.Cga ? CgaColors.Palette1[attribute & GraphicsColourMask] : CgaColors.Text[attribute & ForegroundMask];
                DrawGlyph(code, column * ScreenFont.CellSize, row * ScreenFont.CellSize, colour);
            }
        }
    }

    private void DrawGlyph(byte code, int left, int cellTop, int colour)
    {
        var mask = ScreenFont.Glyph(code, out int top);
        for (int y = 0; y < mask.Length; y++)
        {
            int py = cellTop + top + y;
            if ((uint)py >= Height)
            {
                continue;
            }

            for (int x = 0; x < ScreenFont.CellSize; x++)
            {
                if ((mask[y] & (0x80 >> x)) != 0 && (uint)(left + x) < Width)
                {
                    Pixels[(py * Width) + left + x] = colour;
                }
            }
        }
    }
}
