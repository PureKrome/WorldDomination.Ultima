namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The packed-BCD subtraction the original uses on <c>PLAYER</c> counters: <c>SBB</c> followed by <c>DAS</c>, one byte at a time with the borrow carried
/// to the next byte (for example <c>2599-25bd</c> food, <c>2495-24ae</c> hit points). Evidence: docs/ultima2/exe/ULTIMAII-state.md, "BCD".
/// </summary>
internal static class Bcd
{
    private const int LowNibbleMask = 0x0f;
    private const int LargestDecimalDigit = 9;
    private const byte LargestBcdByte = 0x99;
    private const byte LowAdjust = 0x06;
    private const byte HighAdjust = 0x60;

    /// <summary>The x86 <c>SBB</c> then <c>DAS</c> pair: <paramref name="minuend"/> minus <paramref name="subtrahend"/> minus the borrow, decimal-adjusted.</summary>
    public static byte SubtractWithBorrow(byte minuend, byte subtrahend, bool borrowIn, out bool borrowOut)
    {
        int carryIn = borrowIn ? 1 : 0;
        int difference = minuend - subtrahend - carryIn;
        bool carry = difference < 0;
        bool auxiliaryCarry = (minuend & LowNibbleMask) - (subtrahend & LowNibbleMask) - carryIn < 0;
        byte result = (byte)difference;

        // DAS (decimal adjust after subtraction).
        byte oldResult = result;
        bool oldCarry = carry;
        carry = false;
        if ((result & LowNibbleMask) > LargestDecimalDigit || auxiliaryCarry)
        {
            carry = oldCarry || result < LowAdjust;
            result = (byte)(result - LowAdjust);
        }

        if (oldResult > LargestBcdByte || oldCarry)
        {
            result = (byte)(result - HighAdjust);
            carry = true;
        }

        borrowOut = carry;
        return result;
    }

    /// <summary>
    /// Subtracts <paramref name="amount"/> from the last byte of the big-endian BCD <paramref name="field"/>, carrying the borrow into the earlier bytes.
    /// Returns false when the borrow leaves the first byte (the original then ends in <c>player_dies</c>).
    /// </summary>
    public static bool Subtract(Span<byte> field, byte amount)
    {
        bool borrow = false;
        for (int i = field.Length - 1; i >= 0; i--)
        {
            byte subtrahend = i == field.Length - 1 ? amount : (byte)0;
            field[i] = SubtractWithBorrow(field[i], subtrahend, borrow, out borrow);
        }

        return !borrow;
    }
}
