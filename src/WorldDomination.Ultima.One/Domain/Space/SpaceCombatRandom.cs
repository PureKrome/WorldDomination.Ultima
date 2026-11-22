namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed class SpaceCombatRandom(ushort seed)
{
    private ushort _seed = seed;

    // 3bd3 -> 5bd3 -> 5803: fold DOS time and add the player seed, after grid generation.
    internal static ushort Seed(ushort recordSeed, DateTimeOffset time) =>
        unchecked((ushort)(recordSeed + ClockWord(time)));

    internal static int ClockWord(DateTimeOffset time)
    {
        int clock = (time.Hour << 9) + (time.Minute << 2)
            + (((time.Second << 3) & 255) << 8) + time.Millisecond / 10;
        return (clock ^ 0x91eb) & 0xfff;
    }

    internal void Reseed(ushort value) => _seed = value;

    // 5fff: a nonzero sample folds onto 1..span; zero selects the lower endpoint.
    internal int Next(int minimum, int maximum)
    {
        int sum = unchecked((ushort)(_seed + 0x9248));
        _seed = unchecked((ushort)((sum >> 3) | (sum << 13)));
        int sample = _seed & 0x3ff;
        return minimum + (sample == 0 ? 0 : 1 + (sample - 1) % (maximum - minimum));
    }
}
