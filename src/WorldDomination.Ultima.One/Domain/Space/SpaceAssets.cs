using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Read-only scene and sprite data for the supported DOS SPACE executable.</summary>
public sealed class SpaceAssets
{
    private const int ExecutableSize = 39824, BankSize = 7296, HeaderSize = 0x200;
    private const int DataSegment = 0x72d, DataStart = HeaderSize + DataSegment * 16;
    private readonly byte[] _layout, _ships;

    private SpaceAssets(VideoAdapter adapter, byte[] layout, byte[] ships)
    {
        Adapter = adapter;
        _layout = layout;
        _ships = ships;
    }

    internal VideoAdapter Adapter { get; }
    internal ReadOnlySpan<byte> Ships => _ships;

    /// <summary>Reads the executable layout and the selected adapter's flight bank; never opens a player file.</summary>
    public static SpaceAssets Load(VideoAdapter adapter, Func<string, int, byte[]> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        const string executable = "SPACE.EXE";
        byte[] file = readFile(executable, ExecutableSize);
        if (file.Length != ExecutableSize || Word(file, 0) != 0x5a4d || Word(file, 8) * 16 != HeaderSize
            || file[HeaderSize] != 0xb8 || Word(file, HeaderSize + 1) != DataSegment)
        {
            throw new InvalidDataException($"{executable}: unsupported flight layout.");
        }

        string bank = adapter switch
        {
            VideoAdapter.Cga => "CGASPACE.BIN",
            VideoAdapter.Ega => "EGASPACE.BIN",
            VideoAdapter.Tandy => "T1KSPACE.BIN",
            _ => throw new ArgumentOutOfRangeException(nameof(adapter))
        };
        var assets = new SpaceAssets(
            adapter,
            file.AsSpan(DataStart, 0xb1e).ToArray(),
            readFile(bank, BankSize));
        if (assets.Ships.Length != BankSize || !assets.ValidPattern(0x22e, 19 * 18, 2)
            || !assets.ValidPattern(0x4da, 20 * 20, 1) || !assets.ValidPattern(0x7fa, 21 * 18, 4)
            || !assets.ValidBerths())
        {
            throw new InvalidDataException($"{executable} / {bank}: invalid flight data.");
        }

        return assets;
    }

    internal short ReadWord(int offset) => Word(_layout, offset);

    private bool ValidPattern(int offset, int count, int max)
    {
        bool hasPixels = false;
        for (int i = 0; i < count; i++)
        {
            int value = ReadWord(offset + i * sizeof(short));
            if (value < 0 || value > max)
            {
                return false;
            }

            hasPixels |= value != 0;
        }

        return hasPixels;
    }

    private bool ValidBerths()
    {
        const int offsetWords = 4 * 3;
        for (int i = 0; i < offsetWords * sizeof(short); i += sizeof(short))
        {
            if (ReadWord(0xaee + i) + 200 is < 20 or > 275 || ReadWord(0xb06 + i) + 100 is < 10 or > 130)
            {
                return false;
            }
        }

        return true;
    }

    private static short Word(ReadOnlySpan<byte> file, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(file[offset..]);
}
