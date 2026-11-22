namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

// OUT b4c3: return the lower endpoint only when the masked draw is zero.
internal sealed class DungeonRandom(ushort seed)
{
    private ushort _seed = seed;

    internal void Reseed(ushort value) => _seed = value;

    internal int Next(int low, int high)
    {
        int span = Math.Min(high, 255) - low;
        int value = Draw();
        return low + (value == 0 ? 0 : 1 + (value - 1) % span);
    }

    // b4e2 uses unsigned bounds. An equal bound with a nonzero draw would loop forever in DOS.
    internal bool TryDamage(int low, int high, out int damage)
    {
        int span = unchecked((ushort)(Math.Min((int)(ushort)high, 255) - low));
        int value = Draw();
        damage = (low + (value == 0 || span == 0 ? 0 : 1 + (value - 1) % span)) & 0xff;
        return span != 0 || value == 0;
    }

    private int Draw()
    {
        int sum = unchecked((ushort)(_seed + 0x9248));
        _seed = unchecked((ushort)((sum >> 3) | (sum << 13)));
        return _seed & 0x3ff;
    }

    internal static ushort ContentsSeed(DateTimeOffset localTime)
    {
        int minutesAndHours = (localTime.Hour << 9) + (localTime.Minute << 2);
        int secondsAndHundredths = ((localTime.Second << 3 & 0xff) << 8) + localTime.Millisecond / 10;
        return (ushort)((((minutesAndHours + secondsAndHundredths) ^ 0x91eb) & 0xfff) + 0x6f1);
    }
}
