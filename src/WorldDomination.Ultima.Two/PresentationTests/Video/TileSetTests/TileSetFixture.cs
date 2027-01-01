namespace WorldDomination.Ultima.Two.PresentationTests.Video.TileSetTests;

internal static class TileSetFixture
{
    internal const int HeaderBytes = 0x200;

    internal const int DataStart = HeaderBytes + 0x7410;

    // An MZ image with a 0x200 byte header (0x20 paragraphs), 0x7410 bytes of code and the data segment's tile table and bitmaps; bitmap n is filled with n.
    internal static byte[] SyntheticExe()
    {
        var exe = new byte[DataStart + 0x16b0];
        exe[0] = (byte)'M';
        exe[1] = (byte)'Z';
        exe[8] = 0x20;
        for (int n = 0; n < TileSet.Count; n++)
        {
            int pointer = 0x630 + (0x42 * n);
            exe[DataStart + 0x5b0 + (2 * n)] = (byte)pointer;
            exe[DataStart + 0x5b0 + (2 * n) + 1] = (byte)(pointer >> 8);
            exe[DataStart + pointer] = 4;
            exe[DataStart + pointer + 1] = 0x10;
            Array.Fill(exe, (byte)n, DataStart + pointer + 2, TileSet.PixelBytes);
        }

        return exe;
    }
}
