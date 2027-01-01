namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

internal static class PixelBufferFixture
{
    internal const int Ink = 0xabcdef;

    internal static List<(int X, int Y)> Lit(PixelBuffer buffer)
    {
        var lit = new List<(int, int)>();
        for (int i = 0; i < buffer.Pixels.Length; i++)
        {
            if (buffer.Pixels[i] != 0)
            {
                lit.Add((i % PixelBuffer.Width, i / PixelBuffer.Width));
            }
        }

        return lit;
    }

    internal sealed class FixedGlyphs(int top, byte[] mask) : IGlyphSource
    {
        public ReadOnlySpan<byte> GetMask(char character, out int rowOffset)
        {
            rowOffset = top;
            return mask;
        }
    }
}
