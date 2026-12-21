using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>The <c>CLC; ADC AL,1; DAA</c> that adds one found, stolen or given item to a packed-BCD count; the carry out is dropped, so 99 becomes 00 (bugs row 20).</summary>
internal static class FoundCounter
{
    private const byte LargestCount = 0x99;

    /// <summary>The count plus one; with <paramref name="fixWrap"/> a count of 99 stays 99.</summary>
    public static byte Increment(byte count, bool fixWrap)
    {
        byte next = BcdSum.Add(count, 1, carryIn: false, out bool carry);
        return fixWrap && carry ? LargestCount : next;
    }
}
