namespace WorldDomination.Ultima.Two.Domain.Creation;

/// <summary>Packed-BCD arithmetic with the x86 <c>DAA</c> and <c>DAS</c> semantics the game uses for every counter (docs/ultima2/exe/ULTIMAII-state.md, "BCD").</summary>
internal static class Bcd
{
    private const int LowNibbleMask = 0x0f;
    private const int HighCorrection = 0x60;
    private const int LowCorrection = 0x06;
    private const int LargestLowDigit = 9;
    private const int LargestHighByte = 0x99;

    /// <summary><c>ADD AL,b</c> then <c>DAA</c>: the sum as packed BCD, wrapping at 100 (the carry is dropped, as the game drops it).</summary>
    public static byte Add(byte a, byte b)
    {
        int sum = a + b;
        bool carry = sum > byte.MaxValue;
        bool auxiliary = ((a & LowNibbleMask) + (b & LowNibbleMask)) > LowNibbleMask;
        int result = sum & byte.MaxValue;
        int old = result;

        if ((result & LowNibbleMask) > LargestLowDigit || auxiliary)
        {
            result = (result + LowCorrection) & byte.MaxValue;
        }

        if (old > LargestHighByte || carry)
        {
            result = (result + HighCorrection) & byte.MaxValue;
        }

        return (byte)result;
    }

    /// <summary><c>SUB AL,b</c> then <c>DAS</c>: the difference as packed BCD, and the borrow (the carry flag) that <c>JC</c> tests.</summary>
    public static byte Subtract(byte a, byte b, out bool borrow)
    {
        bool carry = a < b;
        bool auxiliary = (a & LowNibbleMask) < (b & LowNibbleMask);
        int result = (a - b) & byte.MaxValue;
        int old = result;
        borrow = false;

        if ((result & LowNibbleMask) > LargestLowDigit || auxiliary)
        {
            borrow = carry || result < LowCorrection;
            result = (result - LowCorrection) & byte.MaxValue;
        }

        if (old > LargestHighByte || carry)
        {
            result = (result - HighCorrection) & byte.MaxValue;
            borrow = true;
        }

        return (byte)result;
    }
}
