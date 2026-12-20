namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The ten places of the flight (<c>CS:7012</c>, <c>701c</c>, <c>7026</c>: three 10-byte tables, one each for the XENO, YAKO and ZABO coordinate) and their names
/// (<c>70f5-7181</c>). The index is the destination number <c>[6d]</c>; the match is exact on all three coordinates (<c>7064-708b</c>), searched from index 9 down to 0.
/// The sun at (4, 4, 4) is checked first (<c>7031-705d</c>). Evidence: docs/exe/ULTIMAII-space.md.
/// </summary>
public static class SpaceDestinations
{
    /// <summary>The number of destinations, 0 (EARTH) to 9 (the last place).</summary>
    public const int Count = 10;

    /// <summary>The value <c>[6d]</c> takes when no destination matches (<c>70a9-70ab</c>, <c>YOU ARE IN DEEP SPACE.</c>).</summary>
    public const byte DeepSpace = 0x0a;

    /// <summary>The coordinate value of the sun on all three axes (<c>7031-7044</c>).</summary>
    public const byte SunCoordinate = 4;

    // CS:7012, CS:701c, CS:7026 (checked against the EXE bytes by the test that reads the installed file when present).
    private static readonly byte[] XTable = [6, 5, 3, 6, 1, 2, 9, 4, 0, 9];
    private static readonly byte[] YTable = [6, 4, 3, 2, 3, 8, 4, 0, 1, 9];
    private static readonly byte[] ZTable = [6, 5, 4, 3, 4, 5, 6, 5, 4, 9];

    // The names printed after "YOU ARE ORBITING " (70f5-7181); index 9 prints "X." (717a), not a name.
    private static readonly string[] Names =
    [
        "EARTH.", "MERCURY.", "VENUS.", "MARS.", "JUPITER.", "SATURN.", "URANUS.", "NEPTUNE.", "PLUTO.", "X."
    ];

    /// <summary>The three coordinates of destination <paramref name="index"/> (0-9), in the order XENO, YAKO, ZABO.</summary>
    public static (byte X, byte Y, byte Z) Coordinates(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        return (XTable[index], YTable[index], ZTable[index]);
    }

    /// <summary>The text after <c>YOU ARE ORBITING </c> for destination <paramref name="index"/>, with its full stop; the original appends a carriage return.</summary>
    public static string Name(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        return Names[index];
    }

    /// <summary>The destination whose three coordinates equal the arguments, searched from 9 down to 0 as the original does; null when none matches.</summary>
    public static byte? Find(byte x, byte y, byte z)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            if (XTable[i] == x && YTable[i] == y && ZTable[i] == z)
            {
                return (byte)i;
            }
        }

        return null;
    }
}
