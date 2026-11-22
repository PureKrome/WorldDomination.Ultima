using System.Buffers.Binary;

namespace WorldDomination.Ultima.One.Domain.Mondain;

internal sealed class MondainRandom(ushort seed)
{
    private ushort _seed = seed;

    // 3bcd, 2051, 37fd: add the record seed to the folded DOS local clock.
    internal static ushort Seed(ReadOnlySpan<byte> record, DateTimeOffset time)
    {
        int clock = (time.Hour << 9) + (time.Minute << 2)
            + (((time.Second << 3) & 255) << 8) + time.Millisecond / 10;
        return unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(record[0x32..])
            + ((clock ^ 0x91eb) & 0xfff)));
    }

    // 4069: a nonzero sample folds onto 1..span; zero selects the lower endpoint.
    internal int Next(int minimum, int maximum)
    {
        int sum = unchecked((ushort)(_seed + 0x9248));
        _seed = unchecked((ushort)((sum >> 3) | (sum << 13)));
        int sample = _seed & 0x3ff;
        int span = maximum - minimum;
        return minimum + (sample == 0 || span == 0 ? 0 : 1 + (sample - 1) % span);
    }
}
