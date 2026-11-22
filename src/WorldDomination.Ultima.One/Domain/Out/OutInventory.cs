using System.Buffers.Binary;

namespace WorldDomination.Ultima.One.Domain.Out;

// A view of the active PLAYER record, not a second inventory to synchronize.
internal sealed class OutInventory(byte[] record)
{
    internal static int Count(OutItemKind kind) => kind switch
    {
        OutItemKind.Armour => 6,
        OutItemKind.Weapon => 16,
        OutItemKind.Spell => 11,
        OutItemKind.Vehicle => 8,
        OutItemKind.Gem => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    internal int Owned(OutItemKind kind, int index) => Read(OwnedOffset(kind, index));

    internal void ChangeOwned(OutItemKind kind, int index, int delta)
    {
        int offset = OwnedOffset(kind, index);
        Write(offset, Read(offset) + delta);
    }

    internal int Readied(OutItemKind kind) => Read(ReadiedOffset(kind));

    internal void SetReadied(OutItemKind kind, int index) => Write(ReadiedOffset(kind), index);

    private static int ReadiedOffset(OutItemKind kind) => kind switch
    {
        OutItemKind.Weapon => 0x2a,
        OutItemKind.Spell => 0x2c,
        OutItemKind.Armour => 0x2e,
        OutItemKind.Vehicle => 0x30,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static int OwnedOffset(OutItemKind kind, int index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, (uint)Count(kind));
        int start = kind switch
        {
            OutItemKind.Gem => 0x4c,
            OutItemKind.Armour => 0x54,
            OutItemKind.Weapon => 0x60,
            OutItemKind.Spell => 0x80,
            _ => 0x96
        };
        return start + 2 * index;
    }

    private short Read(int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(offset));

    private void Write(int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(offset), unchecked((short)value));
}
