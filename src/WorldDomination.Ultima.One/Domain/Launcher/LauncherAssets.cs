namespace WorldDomination.Ultima.One.Domain.Launcher;

// Launcher picture, palette and castle helpers. The DOS data lives in LauncherData; ULTIMA.EXE is never read.
public static class LauncherAssets
{
    internal const int LogoRows = 64;
    internal const int LogoColumns = 275;
    private static readonly int[] CgaPalette = [0x000000, 0x00AAAA, 0xAA00AA, 0xAAAAAA];
    private static readonly int[] NormalPalette = ToPalette(LauncherData.NormalPaletteRegisters);
    private static readonly int[] CastlePalette = ToPalette(LauncherData.CastlePaletteRegisters);

    public static string CastleFileName(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? "CASTLE.4" : "CASTLE.16";

    /// <summary>The castle picture of the game folder, found in any letter case.</summary>
    /// <exception cref="FileNotFoundException">The file is not in the folder.</exception>
    public static string CastleFilePath(string gameDirectory, VideoAdapter adapter, IGameFileResolver? resolver = null) =>
        (resolver ?? GameFileResolver.Default).Find(gameDirectory, CastleFileName(adapter))
        ?? throw new FileNotFoundException($"{CastleFileName(adapter)}: file not found.", CastleFileName(adapter));

    private const int CgaBankSize = 0x2000, CgaRowBytes = LauncherSession.Width / 4;

    internal static int CastleFileSize(VideoAdapter adapter) => adapter == VideoAdapter.Cga
        ? CgaBankSize + LauncherSession.Height / 2 * CgaRowBytes
        : LauncherSession.Height * (LauncherSession.Width / 2);

    internal static byte[] DecodeCastle(ReadOnlySpan<byte> file, VideoAdapter adapter)
    {
        bool cga = adapter == VideoAdapter.Cga;
        const int cgaBankSize = CgaBankSize, cgaRowBytes = CgaRowBytes;
        int expected = CastleFileSize(adapter);
        if (file.Length < expected)
        {
            throw new InvalidDataException($"{CastleFileName(adapter)} must contain at least {expected} bytes (found {file.Length}).");
        }

        var pixels = new byte[LauncherSession.Width * LauncherSession.Height];
        for (int y = 0; y < LauncherSession.Height; y++)
        {
            int row = cga ? (y & 1) * cgaBankSize + y / 2 * cgaRowBytes : y * 160;
            for (int x = 0; x < LauncherSession.Width; x++)
            {
                pixels[y * LauncherSession.Width + x] = cga
                    ? (byte)((file[row + x / 4] >> (6 - 2 * (x % 4))) & 3)
                    : (byte)((file[row + x / 2] >> (4 - 4 * (x % 2))) & 15);
            }
        }
        return pixels;
    }

    internal static ReadOnlySpan<int> Palette(VideoAdapter adapter, bool castle) =>
        adapter == VideoAdapter.Cga ? CgaPalette : castle ? CastlePalette : NormalPalette;

    internal static bool LogoPixel(int row, int column, bool fizzle)
    {
        // 1000:0744 tests against 199; 1000:0926 tests against 198.
        int split = fizzle ? 199 : 198;
        if (column < split)
        {
            return LauncherData.LogoLeft[row][column] == '*';
        }

        // The DOS right-hand rows end in a NUL, which is never a lit pixel.
        string right = LauncherData.LogoRight[row];
        int index = column - split;
        return index < right.Length && right[index] == '*';
    }

    internal static bool FlagPixel(int frame, int x, int y) => LauncherData.FlagFrames[frame * 0x40 + y * 8 + x] != 0;

    private static int[] ToPalette(ReadOnlySpan<byte> registers)
    {
        int[] palette = new int[16];
        for (int i = 0; i < palette.Length; i++)
        {
            int value = registers[i];
            int Channel(int high, int low) => ((value >> high) & 1) * 0xAA + ((value >> low) & 1) * 0x55;
            palette[i] = Channel(2, 5) << 16 | Channel(1, 4) << 8 | Channel(0, 3);
        }
        return palette;
    }

    internal readonly record struct TextLine(int Column, int Row, string Value);
}
