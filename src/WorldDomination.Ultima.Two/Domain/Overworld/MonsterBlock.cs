namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The 0x100-byte <c>MONX##</c> block loaded to <c>DS:0137</c>: eight arrays of 32 slots (bases <c>+0x137</c>, <c>+0x157</c>, <c>+0x177</c>, <c>+0x197</c>,
/// <c>+0x1b7</c>, <c>+0x1d7</c>, <c>+0x1f7</c>, <c>+0x217</c>). Array 0 is x and array 1 is y (<c>4f15</c>, <c>4f27</c>); array 5 holds the object byte tested by
/// <c>U</c> (<c>4239</c>); the others are the monster slice's. Only the layout is ported here. Evidence: docs/ultima2/exe/ULTIMAII-data.md, "Data segment map".
/// </summary>
public sealed class MonsterBlock
{
    /// <summary>The bytes the game reads from the file (<c>CX = 0x100</c> at <c>22bf</c>).</summary>
    public const int Size = 0x100;

    /// <summary>The number of monster slots, 32 (<c>DI</c> counts 0x1f down to 1 in the slot loops).</summary>
    public const int SlotCount = 32;

    /// <summary>The number of per-slot arrays, 8.</summary>
    public const int ArrayCount = Size / SlotCount;

    private readonly byte[] _bytes;

    private MonsterBlock(byte[] bytes) => _bytes = bytes;

    /// <summary>A block of zeros.</summary>
    public static MonsterBlock Empty => new(new byte[Size]);

    /// <summary>Creates a block from the first <see cref="Size"/> bytes; false when fewer are given.</summary>
    public static bool TryCreate(ReadOnlySpan<byte> bytes, out MonsterBlock? block)
    {
        block = bytes.Length < Size ? null : new MonsterBlock(bytes[..Size].ToArray());
        return block is not null;
    }

    /// <summary>One byte of one array for one slot.</summary>
    public byte this[int array, int slot]
    {
        get => _bytes[Index(array, slot)];
        set => _bytes[Index(array, slot)] = value;
    }

    /// <summary>The block bytes (a copy).</summary>
    public byte[] ToBytes() => (byte[])_bytes.Clone();

    private static int Index(int array, int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(array);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(array, ArrayCount);
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, SlotCount);
        return (array * SlotCount) + slot;
    }
}
