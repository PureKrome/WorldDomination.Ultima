using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Read-only scene and sprite data for the supported DOS SPACE executable.</summary>
public sealed class SpaceAssets
{
    private const int ExecutableSize = 39824, FlightBankSize = 7296, FightBankSize = 3192, HeaderSize = 0x200;
    private const int DataSegment = 0x72d, DataStart = HeaderSize + DataSegment * 16;
    private readonly byte[] _layout, _ships, _fighters;

    private SpaceAssets(
        VideoAdapter adapter,
        byte[] layout,
        byte[] ships,
        byte[] fighters)
    {
        Adapter = adapter;
        _layout = layout;
        _ships = ships;
        _fighters = fighters;
    }

    internal VideoAdapter Adapter { get; }
    internal ReadOnlySpan<byte> Ships => _ships;
    internal ReadOnlySpan<byte> Fighters => _fighters;

    /// <summary>Reads the executable layout and the adapter's flight and combat banks; never opens a player file.</summary>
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

        string prefix = adapter switch
        {
            VideoAdapter.Cga => "CGA",
            VideoAdapter.Ega => "EGA",
            VideoAdapter.Tandy => "T1K",
            _ => throw new ArgumentOutOfRangeException(nameof(adapter))
        };
        string bank = $"{prefix}SPACE.BIN", fightBank = $"{prefix}FIGHT.BIN";
        var assets = new SpaceAssets(
            adapter,
            file.AsSpan(DataStart, 0xcb0).ToArray(),
            readFile(bank, FlightBankSize),
            readFile(fightBank, FightBankSize));
        if (assets.Ships.Length != FlightBankSize || !assets.ValidPattern(0x22e, 19 * 18, 2)
            || !assets.ValidPattern(0x4da, 20 * 20, 1) || !assets.ValidPattern(0x7fa, 21 * 18, 4)
            || !assets.ValidBerths())
        {
            throw new InvalidDataException($"{executable} / {bank}: invalid flight data.");
        }

        if (assets.Fighters.Length != FightBankSize || !assets.ValidCombatLayout())
        {
            throw new InvalidDataException($"{executable} / {fightBank}: invalid combat data.");
        }

        return assets;
    }

    internal short ReadWord(int offset) => Word(_layout, offset);

    // SPACE 2326–234c and 3330: hit boxes and retrace counts are executable data, not sprite dimensions.
    internal SpaceHitBox FighterHitBox(int frame)
    {
        int entry = frame * sizeof(short);
        return new(
            ReadWord(0x212 + entry),
            ReadWord(0x220 + entry),
            ReadWord(0x1f6 + entry),
            ReadWord(0x204 + entry));
    }

    internal int Retraces(int speed) => ReadWord(0xc9e + speed * sizeof(short));

    private bool ValidCombatLayout()
    {
        for (int frame = 0; frame < 7; frame++)
        {
            var box = FighterHitBox(frame);
            // Right and bottom also locate the attack beam. Do not impose ordering on the signed hit bounds:
            // in the original frame zero, Top is 5 and Bottom is 4, so it draws but can never be hit.
            if (box.Right is < 0 or > 23 || box.Bottom is < 0 or > 18)
            {
                return false;
            }
        }

        for (int speed = 1; speed <= 8; speed++)
        {
            if (Retraces(speed) is < 1 or > 8)
            {
                return false;
            }
        }

        return true;
    }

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
            int x = ReadWord(0xaee + i);
            // 09af can put the station at X=50. Do not accept bank data that draws off the left edge.
            if (x + 50 < 0 || x + 200 > 275 || ReadWord(0xb06 + i) + 100 is < 10 or > 130)
            {
                return false;
            }
        }

        return true;
    }

    private static short Word(ReadOnlySpan<byte> file, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(file[offset..]);
}
