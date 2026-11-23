using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Read-only scene and sprite data for the supported DOS SPACE executable.</summary>
public sealed class SpaceAssets
{
    private const int FlightBankSize = 7296, FightBankSize = 3192, HeaderSize = 0x200;
    private const int DataSegment = 0x72d, DataStart = HeaderSize + DataSegment * 16;
    // The layout runs through the Ztats name tables (DS:13e8-1656), the Ztats texts (DS:25cc-263f) and the cursor frames (DS:2686-26ad).
    private const int RetraceTable = 0xc9e, MaxSpeed = 8, LayoutSize = 0x26b0, CursorTable = 0x2686;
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
        byte[] file = readFile(executable, DataStart + LayoutSize);
        if (file.Length < DataStart + LayoutSize)
        {
            throw new InvalidDataException($"{executable}: truncated flight tables.");
        }

        if (Word(file, 0) != 0x5a4d || Word(file, 8) * 16 != HeaderSize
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
            file.AsSpan(DataStart, LayoutSize).ToArray(),
            ReadBank(readFile, bank, FlightBankSize),
            ReadBank(readFile, fightBank, FightBankSize));
        if (!assets.ValidPattern(0x22e, 19 * 18, 2)
            || !assets.ValidPattern(0x4da, 20 * 20, 1) || !assets.ValidPattern(0x7fa, 21 * 18, 4)
            || !assets.ValidBerths())
        {
            throw new InvalidDataException($"{executable}: invalid flight data.");
        }

        if (!assets.ValidCombatLayout())
        {
            throw new InvalidDataException($"{executable}: invalid combat data.");
        }

        return assets;
    }

    private static byte[] ReadBank(
        Func<string, int, byte[]> readFile,
        string name,
        int length)
    {
        byte[] bytes = readFile(name, length);
        return bytes.Length >= length ? bytes[..length] :
            throw new InvalidDataException($"{name}: expected at least {length} bytes.");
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

    // 6ad8: the blinking cursor is five 8 x 8 bitmaps, one byte a row with the least significant bit leftmost; the fifth is blank.
    internal ReadOnlySpan<byte> CursorFrame(int frame) => _layout.AsSpan(CursorTable + frame * 8, 8);

    internal int Retraces(int speed) => ReadWord(RetraceTable + speed * sizeof(short));

    // A near-pointer table in the data segment: word `index` at `table` points at a NUL-terminated name.
    // A pointer outside the loaded layout has no name.
    internal string Name(int table, int index)
    {
        return Text((ushort)ReadWord(table + index * sizeof(short)));
    }

    // The NUL-terminated game text at a data-segment offset (U1-16: every text is read from the executable).
    internal string Text(int offset)
    {
        if (offset >= _layout.Length)
        {
            return string.Empty;
        }

        var text = _layout.AsSpan(offset);
        int end = text.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? text : text[..end]);
    }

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

        for (int speed = 1; speed <= MaxSpeed; speed++)
        {
            if (Retraces(speed) < 0)
            {
                return false;
            }
        }

        return true;
    }

    private bool ValidPattern(int offset, int count, int max)
    {
        for (int i = 0; i < count; i++)
        {
            int value = ReadWord(offset + i * sizeof(short));
            if (value < 0 || value > max)
            {
                return false;
            }
        }

        return true;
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
