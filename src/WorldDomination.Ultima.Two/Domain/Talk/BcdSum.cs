namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>The x86 <c>ADC</c> then <c>DAA</c> pair the shops use on packed-BCD counters (the matching subtraction is <c>Overworld.Bcd</c>).</summary>
internal static class BcdSum
{
    private const int LowNibbleMask = 0x0f;
    private const int LargestDecimalDigit = 9;
    private const int LargestBcdByte = 0x99;
    private const int LowAdjust = 6;
    private const int HighAdjust = 0x60;
    private const int ByteModulus = 0x100;

    /// <summary><paramref name="left"/> plus <paramref name="right"/> plus the carry, decimal-adjusted, with the carry out.</summary>
    public static byte Add(byte left, byte right, bool carryIn, out bool carryOut)
    {
        int carry = carryIn ? 1 : 0;
        int sum = left + right + carry;
        bool carryFlag = sum >= ByteModulus;
        bool auxiliary = (left & LowNibbleMask) + (right & LowNibbleMask) + carry > LowNibbleMask;
        int result = sum % ByteModulus;

        // DAA (decimal adjust after addition).
        int oldResult = result;
        bool oldCarry = carryFlag;
        carryFlag = false;
        if ((result & LowNibbleMask) > LargestDecimalDigit || auxiliary)
        {
            int adjusted = result + LowAdjust;
            carryFlag = oldCarry || adjusted >= ByteModulus;
            result = adjusted % ByteModulus;
        }

        if (oldResult > LargestBcdByte || oldCarry)
        {
            result = (result + HighAdjust) % ByteModulus;
            carryFlag = true;
        }

        carryOut = carryFlag;
        return (byte)result;
    }
}
