namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

// OUT b4c3: return the lower endpoint only when the masked draw is zero.
internal sealed class DungeonRandom(ushort seed)
{
    private ushort _seed = seed;

    internal int Next(int low, int high)
    {
        int span = Math.Min(high, 255) - low;
        int sum = unchecked((ushort)(_seed + 0x9248));
        _seed = unchecked((ushort)((sum >> 3) | (sum << 13)));
        int value = _seed & 0x3ff;
        return low + (value == 0 ? 0 : 1 + (value - 1) % span);
    }

    internal static ushort ContentsSeed(DateTimeOffset localTime)
    {
        int minutesAndHours = (localTime.Hour << 9) + (localTime.Minute << 2);
        int secondsAndHundredths = ((localTime.Second << 3 & 0xff) << 8) + localTime.Millisecond / 10;
        return (ushort)((((minutesAndHours + secondsAndHundredths) ^ 0x91eb) & 0xfff) + 0x6f1);
    }
}
