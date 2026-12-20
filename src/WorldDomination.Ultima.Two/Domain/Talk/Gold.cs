using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary><c>pay_gold</c> (<c>2052-20a7</c>) over the gold bytes <c>[58]:[59]</c> (record offsets 0x22, 0x23).</summary>
internal static class Gold
{
    /// <summary>The record offset of the gold high byte (<c>[58]</c>).</summary>
    public const int HighOffset = 0x22;

    /// <summary>The record offset of the gold low byte (<c>[59]</c>).</summary>
    public const int LowOffset = 0x23;

    /// <summary>
    /// Subtracts the BCD amount (low byte first, the borrow carried up). With no borrow out of the high byte the gold is kept and true is returned; otherwise the
    /// amount is added back (<c>2070-2084</c>) and false is returned: the original then prints <c>YOU DONT HAVE THAT MUCH!</c> and ends the command.
    /// </summary>
    public static bool TryPay(byte[] record, byte high, byte low)
    {
        record[LowOffset] = Bcd.SubtractWithBorrow(record[LowOffset], low, borrowIn: false, out bool borrow);
        record[HighOffset] = Bcd.SubtractWithBorrow(record[HighOffset], high, borrow, out borrow);
        if (!borrow)
        {
            return true;
        }

        record[LowOffset] = BcdSum.Add(record[LowOffset], low, carryIn: false, out bool carry);
        record[HighOffset] = BcdSum.Add(record[HighOffset], high, carry, out _);
        return false;
    }
}
