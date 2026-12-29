namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// <c>shop_price</c> (<c>20ab-2121</c>): the price of item <c>n</c> as four BCD digits. <c>k = n + 8 - bits</c>, where <c>bits</c> is the bit length (at least 1) of the
/// binary sum of Intelligence <c>[50]</c> and Charisma <c>[4e]</c> (a plain byte add, not decimal-adjusted, carry dropped). The price starts at 4 with a previous
/// value of 4 and <c>k</c> times becomes <c>(current + previous, current)</c> with <c>ADC</c>/<c>DAA</c>, so it is <c>4 * Fib(k + 2)</c> modulo 10,000.
/// Evidence: docs/ultima2/exe/ULTIMAII-talk.md, "Common helpers".
/// </summary>
internal static class ShopPrice
{
    private const int FirstPrice = 4;
    private const int ItemBase = 8;
    private const int ByteModulus = 0x100;
    private const int WordModulus = 0x10000;

    /// <summary>The price of item <paramref name="item"/> for a buyer with the given attributes, as (high, low) BCD bytes.</summary>
    public static (byte High, byte Low) Of(int item, byte charisma, byte intelligence)
    {
        int bits = 1;
        for (int rest = ((charisma + intelligence) % ByteModulus) >> 1; rest != 0; rest >>= 1)
        {
            bits++;
        }

        // The loop is a do-while on a 16-bit counter: 0 runs 65,536 times. Callers pass 1 or more, so it is only reached for item 0 and a large sum.
        int count = (((item + ItemBase - bits) % ByteModulus) - 1 + WordModulus) % WordModulus + 1;
        byte currentLow = FirstPrice;
        byte currentHigh = 0;
        byte previousLow = FirstPrice;
        byte previousHigh = 0;
        for (int i = 0; i < count; i++)
        {
            byte low = BcdSum.Add(previousLow, currentLow, carryIn: false, out bool carry);
            byte high = BcdSum.Add(previousHigh, currentHigh, carry, out _);
            previousLow = currentLow;
            previousHigh = currentHigh;
            currentLow = low;
            currentHigh = high;
        }

        return (currentHigh, currentLow);
    }
}
