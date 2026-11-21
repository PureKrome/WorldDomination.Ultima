using System.Buffers.Binary;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Launcher;

public sealed class LauncherAssets
{
    internal const int LogoRows = 64;
    internal const int LogoColumns = 275;
    private const int PrefixWidth = 199;
    private const int SuffixStride = 77; // Includes the terminating NUL read by the original loops.
    private readonly byte[] _logoLeft, _logoRight, _flags;
    private readonly int[] _normalPalette, _castlePalette;
    private static readonly int[] CgaPalette = [0x000000, 0x00AAAA, 0xAA00AA, 0xAAAAAA];

    internal TextLine[] Loading { get; }
    internal TextLine[] LogoCaption { get; }
    internal TextLine[] FirstIntro { get; }
    internal TextLine[] SecondIntro { get; }
    internal TextLine[] Credits { get; }
    internal ushort InitialRandomSeed { get; }

    private LauncherAssets(ReadOnlySpan<byte> data)
    {
        _logoLeft = ReadLogoTable(data, 0x3262, PrefixWidth, PrefixWidth);
        _logoRight = ReadLogoTable(data, 0x4320, SuffixStride - 1, SuffixStride);
        _flags = Slice(data, 0x124, 3 * 0x40).ToArray();
        _normalPalette = ReadPalette(data, 0x49aa);
        _castlePalette = ReadPalette(data, 0x49bc);
        InitialRandomSeed = Word(data, 0x4992);
        if (Word(data, 0x43b4) != 0xCA0)
        {
            throw BadExecutable("unexpected logo dissolve taps");
        }

        Loading = ReadLines(data, (16, 8, 0x26e), (8, 11, 0x277), (0, 21, 0x291));
        LogoCaption = ReadLines(data, (14, 13, 0x453e));
        FirstIntro = ReadLines(data, (5, 12, 0x44b2), (5, 13, 0x44cf), (5, 14, 0x44ec));
        SecondIntro = ReadLines(data, (6, 12, 0x4509), (6, 13, 0x4524));
        Credits = ReadLines(data, (1, 17, 0x43c0), (2, 18, 0x43e7), (11, 19, 0x440a), (6, 23, 0x441f));
    }

    public static LauncherAssets Read(ReadOnlySpan<byte> executable)
    {
        // The supported Steam DOS layout starts with MOV AX, 03EDh / MOV DS, AX.
        if (!executable.StartsWith("MZ"u8) || Word(executable, 8) != 0x20 ||
            !Slice(executable, 0x200, 5).SequenceEqual(new byte[] { 0xB8, 0xED, 0x03, 0x8E, 0xD8 }))
        {
            throw BadExecutable("unrecognized MZ or data segment layout");
        }

        const int dataStart = 0x40d0;
        if (executable.Length < dataStart)
        {
            throw BadExecutable("truncated launcher data");
        }

        return new LauncherAssets(executable[dataStart..]);
    }

    public static string CastleFileName(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? "CASTLE.4" : "CASTLE.16";

    internal static byte[] DecodeCastle(ReadOnlySpan<byte> file, VideoAdapter adapter)
    {
        bool cga = adapter == VideoAdapter.Cga;
        int expected = cga ? 16_384 : 32_000;
        if (file.Length != expected)
        {
            throw new InvalidDataException($"{CastleFileName(adapter)} must contain {expected} bytes (found {file.Length}).");
        }

        var pixels = new byte[LauncherSession.Width * LauncherSession.Height];
        for (int y = 0; y < LauncherSession.Height; y++)
        {
            int row = cga ? (y & 1) * 0x2000 + y / 2 * 80 : y * 160;
            for (int x = 0; x < LauncherSession.Width; x++)
            {
                pixels[y * LauncherSession.Width + x] = cga
                    ? (byte)((file[row + x / 4] >> (6 - 2 * (x % 4))) & 3)
                    : (byte)((file[row + x / 2] >> (4 - 4 * (x % 2))) & 15);
            }
        }
        return pixels;
    }

    internal ReadOnlySpan<int> Palette(VideoAdapter adapter, bool castle) =>
        adapter == VideoAdapter.Cga ? CgaPalette : castle ? _castlePalette : _normalPalette;

    internal bool LogoPixel(int row, int column, bool fizzle)
    {
        // 1000:0744 tests against 199; 1000:0926 tests against 198.
        int split = fizzle ? 199 : 198;
        return (column < split
            ? _logoLeft[row * PrefixWidth + column]
            : _logoRight[row * SuffixStride + column - split]) == (byte)'*';
    }

    internal bool FlagPixel(int frame, int x, int y) => _flags[frame * 0x40 + y * 8 + x] != 0;

    private static byte[] ReadLogoTable(ReadOnlySpan<byte> data, int table, int width, int stride)
    {
        var rows = new byte[LogoRows * stride];
        for (int y = 0; y < LogoRows; y++)
        {
            var row = Slice(data, Word(data, table + y * 2), width + 1);
            if (row.IndexOf((byte)0) != width)
            {
                throw BadExecutable("unexpected logo row length");
            }

            row[..width].CopyTo(rows.AsSpan(y * stride));
        }
        return rows;
    }

    private static int[] ReadPalette(ReadOnlySpan<byte> data, int offset)
    {
        var registers = Slice(data, offset, 16);
        int[] palette = new int[16];
        for (int i = 0; i < palette.Length; i++)
        {
            int value = registers[i];
            if (value > 0x3f)
            {
                throw BadExecutable("invalid EGA palette register");
            }

            int Channel(int high, int low) => ((value >> high) & 1) * 0xAA + ((value >> low) & 1) * 0x55;
            palette[i] = Channel(2, 5) << 16 | Channel(1, 4) << 8 | Channel(0, 3);
        }
        return palette;
    }

    private static TextLine[] ReadLines(ReadOnlySpan<byte> data, params (int Column, int Row, int Offset)[] entries)
    {
        var lines = new TextLine[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            var (column, row, offset) = entries[i];
            var bytes = Slice(data, offset, 41 - column);
            int length = bytes.IndexOf((byte)0);
            if (length <= 0 || bytes[..length].IndexOfAnyExceptInRange((byte)32, (byte)126) >= 0)
            {
                throw BadExecutable($"invalid screen text at DS:{offset:x4}");
            }

            lines[i] = new(column, row, Encoding.ASCII.GetString(bytes[..length]));
        }
        return lines;
    }

    private static ReadOnlySpan<byte> Slice(ReadOnlySpan<byte> data, int offset, int length) =>
        offset <= data.Length - length ? data.Slice(offset, length) : throw BadExecutable("truncated launcher data");

    private static ushort Word(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(Slice(data, offset, 2));

    private static InvalidDataException BadExecutable(string problem) =>
        new($"Unsupported ULTIMA.EXE ({problem}). Use the original Steam DOS release.");

    internal readonly record struct TextLine(int Column, int Row, string Value);
}
