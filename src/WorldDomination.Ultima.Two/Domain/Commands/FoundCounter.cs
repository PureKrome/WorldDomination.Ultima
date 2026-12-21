using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// Adds one found, stolen or given item to a packed-BCD count. The original's <c>CLC; ADC AL,1; DAA</c> drops the carry, so 99 wraps to 00; the port stops at 99 (owner decision 2026-12-22, bugs row 20,
/// no faithful option).
/// </summary>
internal static class FoundCounter
{
    private const byte LargestCount = 0x99;

    /// <summary>The count plus one; a count of 99 stays 99.</summary>
    public static byte Increment(byte count)
    {
        byte next = BcdSum.Add(count, 1, carryIn: false, out bool carry);
        return carry ? LargestCount : next;
    }
}
