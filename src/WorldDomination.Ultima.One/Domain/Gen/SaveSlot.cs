using System.Text;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Gen;

public readonly record struct SaveSlot(string? Name, string? Problem = null)
{
    // See docs/ultima1/formats.md and docs/ultima1/exe/GEN.EXE.md (DOS roster reads 15 bytes).
    public const int RecordSize = PlayerRecord.Size;
    private const int RosterNameSize = 15;
    private static readonly Encoding DosEncoding = CodePagesEncodingProvider.Instance.GetEncoding(437)
        ?? throw new InvalidOperationException("Code page 437 is unavailable.");

    public static string FileName(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slot, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slot, PlayerSlotStorage.SlotCount);
        return $"PLAYER{(char)('0' + slot)}.U1";
    }

    public static SaveSlot Read(ReadOnlySpan<byte> record)
    {
        if (record.Length != RecordSize)
        {
            return new(null, "Invalid save size");
        }

        var name = record[..RosterNameSize];
        int terminator = name.IndexOf((byte)0);
        if (terminator >= 0)
        {
            name = name[..terminator];
        }
        else if (record[RosterNameSize] != 0)
        {
            return new(null, "Invalid name");
        }

        if (name.ContainsAnyInRange((byte)0, (byte)31) || name.Contains((byte)127))
        {
            return new(null, "Invalid name");
        }

        string decoded = DosEncoding.GetString(name);
        return string.IsNullOrWhiteSpace(decoded) ? new(null, "Invalid name") : new(decoded);
    }
}
