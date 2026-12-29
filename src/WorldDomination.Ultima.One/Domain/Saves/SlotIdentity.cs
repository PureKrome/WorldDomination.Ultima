using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>Who a slot sidecar belongs to: the character name and the record's seed word (U1-15).</summary>
/// <remarks>The seed (0x32) is written once at creation; nothing in OUT, SPACE or MONDAIN stores to it (docs/ultima1/formats.md).</remarks>
public readonly record struct SlotIdentity(string Name, ushort Seed)
{
    private const int SeedOffset = 0x32;

    public static SlotIdentity From(PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new(SaveSlot.Read(record.Bytes).Name ?? string.Empty,
            BinaryPrimitives.ReadUInt16LittleEndian(record.Bytes[SeedOffset..]));
    }
}
