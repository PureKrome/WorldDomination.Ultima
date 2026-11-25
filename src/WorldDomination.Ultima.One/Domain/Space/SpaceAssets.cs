using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Read-only sprite banks for the supported DOS SPACE flight; the SPACE executable is never read.</summary>
public sealed class SpaceAssets
{
    internal const int FlightBankSize = 7296, FightBankSize = 3192;
    private readonly byte[] _ships, _fighters;

    private SpaceAssets(VideoAdapter adapter, byte[] ships, byte[] fighters)
    {
        Adapter = adapter;
        _ships = ships;
        _fighters = fighters;
    }

    internal VideoAdapter Adapter { get; }
    internal ReadOnlySpan<byte> Ships => _ships;
    internal ReadOnlySpan<byte> Fighters => _fighters;

    /// <summary>Reads the adapter's flight and combat banks; never opens a player file.</summary>
    public static SpaceAssets Load(VideoAdapter adapter, Func<string, int, byte[]> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        string prefix = adapter switch
        {
            VideoAdapter.Cga => "CGA",
            VideoAdapter.Ega => "EGA",
            VideoAdapter.Tandy => "T1K",
            _ => throw new ArgumentOutOfRangeException(nameof(adapter))
        };
        string bank = $"{prefix}SPACE.BIN", fightBank = $"{prefix}FIGHT.BIN";
        return new SpaceAssets(
            adapter,
            ReadBank(readFile, bank, FlightBankSize),
            ReadBank(readFile, fightBank, FightBankSize));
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
}
