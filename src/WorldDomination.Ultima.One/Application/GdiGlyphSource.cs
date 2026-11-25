using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// Temporary GDI-backed glyph masks: each character is rasterised once as Consolas in its 8 x 8 cell, with
/// the look the WinForms host always drew (SingleBitPerPixelGridFit, centred), then reused as a mask. Consolas
/// draws descenders, accents and a few marks outside the cell, onto the rows above and below, so the mask keeps
/// <see cref="Margin"/> rows on each side. A bitmap-font source replaces this class later.
/// </summary>
internal sealed class GdiGlyphSource : IGlyphSource, IDisposable
{
    private const int Cell = PixelBuffer.CellSize, Margin = 3, Rows = Cell + 2 * Margin;
    private readonly Dictionary<char, byte[]> _masks = [];
    private readonly Font _font = new("Consolas", 10, GraphicsUnit.Pixel);
    private readonly StringFormat _format = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
    };

    private readonly Bitmap _scratch = new(Cell, Rows, PixelFormat.Format32bppRgb);

    /// <inheritdoc/>
    public ReadOnlySpan<byte> GetMask(char character, out int top)
    {
        top = -Margin;
        if (!_masks.TryGetValue(character, out byte[]? mask))
        {
            mask = Rasterize(character);
            _masks[character] = mask;
        }

        return mask;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _scratch.Dispose();
        _format.Dispose();
        _font.Dispose();
    }

    private byte[] Rasterize(char character)
    {
        using (var graphics = Graphics.FromImage(_scratch))
        {
            graphics.Clear(Color.Black);
            graphics.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            graphics.DrawString(character.ToString(), _font, Brushes.White, new RectangleF(0, Margin, Cell, Cell), _format);
        }

        var mask = new byte[Rows];
        var data = _scratch.LockBits(new Rectangle(0, 0, Cell, Rows), ImageLockMode.ReadOnly, _scratch.PixelFormat);
        try
        {
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cell; x++)
                {
                    // One bit per pixel text: any lit pixel is ink.
                    if ((Marshal.ReadInt32(data.Scan0, y * data.Stride + x * sizeof(int)) & 0xffffff) != 0)
                    {
                        mask[y] |= (byte)(0x80 >> x);
                    }
                }
            }
        }
        finally
        {
            _scratch.UnlockBits(data);
        }

        return mask;
    }
}
