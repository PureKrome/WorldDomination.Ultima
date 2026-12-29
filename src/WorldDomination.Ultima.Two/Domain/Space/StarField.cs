namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The 64 stars of the flight screen and the small generator that places them (<c>6d3e-6d82</c>, the step <c>6b3e-6c8b</c>). Each star is a pixel; one <see cref="Step"/>
/// moves every star away from the vanishing point <c>([47b], [47c])</c> by a distance that grows with its distance from that point, and a star that would leave the screen
/// is placed again with two draws from the generator (<c>6c8c-6ca9</c>). The star generator is its own two-byte state at <c>CS:6996</c> and <c>CS:6997</c>
/// (<c>6d68</c>), reset to <c>0x3b</c>, <c>0x67</c> by <c>6d5b</c>; it is not the game's <c>random_byte</c>. Drawing (the pixel plots <c>4b76</c> and <c>4baa</c>)
/// and the end-of-step delay belong to the host. Evidence: docs/ultima2/exe/ULTIMAII-space.md.
/// </summary>
public sealed class StarField
{
    /// <summary>The number of stars (<c>6c67</c>: the index runs 0 to 0x3f).</summary>
    public const int StarCount = 64;

    private const byte SeedFirst = 0x3b;
    private const byte SeedSecond = 0x67;
    private const byte GeneratorAdd = 9;
    private const byte YMask = 0x7f;
    private const int DistanceShift = 4;

    // CS:6cac, the horizontal move for a star at distance d from the vanishing point: entry d >> 4 (16 entries, 1 to 16).
    private static readonly byte[] XMoves = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];

    // CS:6cbc, the vertical move: entry d >> 4; only 0 to 7 can be reached, because y stays below 0x80 and the vanishing point's y is 0x10 to 0x6f.
    private static readonly byte[] YMoves = [1, 2, 3, 4, 5, 6, 7, 8];

    private readonly byte[] _x = new byte[StarCount];
    private readonly byte[] _y = new byte[StarCount];
    private byte _first = SeedFirst;
    private byte _second = SeedSecond;

    /// <summary>The vanishing point x, <c>[47b]</c>: <c>0x80</c> straight ahead, <c>0x20</c> left, <c>0xdf</c> right.</summary>
    public byte VanishX { get; set; } = 0x80;

    /// <summary>The vanishing point y, <c>[47c]</c>: <c>0x40</c> straight ahead, <c>0x10</c> climbing, <c>0x6f</c> diving.</summary>
    public byte VanishY { get; set; } = 0x40;

    /// <summary>The x position of star <paramref name="index"/> (<c>[4cd + index]</c>).</summary>
    public byte X(int index) => _x[index];

    /// <summary>The y position of star <paramref name="index"/> (<c>[50d + index]</c>), 0 to 0x7f.</summary>
    public byte Y(int index) => _y[index];

    /// <summary>Puts a star at a position; the tests use it to check single moves.</summary>
    internal void SetStar(int index, byte x, byte y)
    {
        _x[index] = x;
        _y[index] = y;
    }

    /// <summary>Resets the star generator (<c>6d5b</c>).</summary>
    public void ResetGenerator()
    {
        _first = SeedFirst;
        _second = SeedSecond;
    }

    /// <summary>One draw of the star generator (<c>6d68</c>): <c>new = first + 9 + second + carry</c>, then the old first byte becomes the second.</summary>
    public byte NextGeneratorByte()
    {
        int sum = _first + GeneratorAdd;
        int carry = sum >> 8;
        byte value = (byte)(sum + _second + carry);
        _second = _first;
        _first = value;
        return value;
    }

    /// <summary>Places all stars (<c>6d3e</c>): the generator is reset, then stars 63 down to 0 each take x from one draw and y from the next, masked to 0x7f.</summary>
    public void Initialize()
    {
        ResetGenerator();
        for (int i = StarCount - 1; i >= 0; i--)
        {
            _x[i] = NextGeneratorByte();
            _y[i] = (byte)(NextGeneratorByte() & YMask);
        }
    }

    /// <summary>
    /// One pass over the stars (<c>6b3e-6c8b</c>), star 0 first. <paramref name="afterStar"/> runs after each star, where the original updates the engine sound
    /// (<c>6c33-6c59</c>); it is the caller's because that part depends on the mode.
    /// </summary>
    public void Step(Action? afterStar = null)
    {
        for (int i = 0; i < StarCount; i++)
        {
            if (!TryMove(i, out byte newX, out byte newY))
            {
                newX = NextGeneratorByte();
                newY = (byte)(NextGeneratorByte() & YMask);
            }

            _x[i] = newX;
            _y[i] = newY;
            afterStar?.Invoke();
        }
    }

    // 6b47-6bf3: the new position, or false when the star would leave the screen (6c8c).
    private bool TryMove(int index, out byte newX, out byte newY)
    {
        newX = 0;
        newY = 0;
        byte x = _x[index];
        byte y = _y[index];
        if (x >= VanishX)
        {
            int moved = x + XMoves[(x - VanishX) >> DistanceShift];
            if (moved > byte.MaxValue)
            {
                return false;
            }

            newX = (byte)moved;
        }
        else
        {
            int moved = x - XMoves[(byte)(~(x - VanishX)) >> DistanceShift];
            if (moved < 0)
            {
                return false;
            }

            newX = (byte)moved;
        }

        int vertical;
        if (y >= VanishY)
        {
            vertical = y + YMoves[(y - VanishY) >> DistanceShift];
        }
        else
        {
            vertical = y - YMoves[(byte)(~(y - VanishY)) >> DistanceShift];
        }

        if (vertical is < 0 or > YMask)
        {
            return false;
        }

        newY = (byte)vertical;
        return true;
    }
}
