namespace WorldDomination.Ultima.Two.Domain.Bugs;

/// <summary>
/// One switch per original <c>ULTIMAII.EXE</c> bug that is ported faithfully by default and can be fixed by choice (U2-01 in docs/decisions.md). Every switch
/// defaults to false: the original behaviour. Bugs that crash or hang the game have no switch because they are always fixed, and reads outside a table that would
/// expose EXE code or other buffers are always refused; both classes are listed in docs/bugs_and_differences.md. The settings UI that sets these belongs to a later
/// U2 host project.
/// </summary>
public sealed record OriginalBugs
{
    /// <summary>The original behaviour for every switch.</summary>
    public static OriginalBugs Faithful { get; } = new();

    /// <summary>
    /// Bugs row 8 (<c>5929</c>): when true, a wrong key at the TYPE step only waits again; when false, it also subtracts <c>'1'</c> from the race byte again
    /// (<c>5879</c>), shifting the saved race by 0x31 per wrong key.
    /// </summary>
    public bool FixRaceShift { get; init; }

    /// <summary>
    /// Bugs row 9 (<c>5995</c>): when true, Backspace in the name clears name byte 0 too; when false, byte 0 keeps the first letter of the earlier attempt.
    /// </summary>
    public bool FixNameFirstByte { get; init; }

    /// <summary>
    /// Bugs row 16 (<c>181a</c>, <c>19a4</c>, <c>1abb</c>, <c>1e44</c>, <c>1f6a</c>): when true, a shop purchase leaves a counter (food hundreds, armour, weapons, spell charges) at 99 when
    /// it is full; when false, the decimal add drops its carry and 99 wraps to 00 (or 04 for five spell charges).
    /// </summary>
    public bool FixShopCounterWrap { get; init; }

    /// <summary>
    /// Bugs row 17 (<c>1876</c>): when true, a female cleric (any sex byte but <c>M</c>, the rule of <c>505f</c>) is greeted as <c>SISTER</c>; when false, the greeting tests the sex byte against 1,
    /// which character creation never stores (it stores <c>M</c> or <c>F</c>), so the greeting is always <c>BROTHER</c>.
    /// </summary>
    public bool FixClericSisterTitle { get; init; }

    /// <summary>
    /// Bugs row 15 (<c>1647-164c</c>): when true, a pub purchase uses the roll the original computes (<c>random_byte and 3</c>, so gossip 0-3) instead of throwing it away; when false, the
    /// roll is overwritten by 1 (<c>MOV AL,1</c>) and every purchase gets gossip 1. Which gossip the roll was meant to pick is not in the evidence, so the fix uses the roll as the
    /// gossip index the tip path uses (<c>[25]</c>); owner decision pending.
    /// </summary>
    public bool FixPubBuyGossipRoll { get; init; }

    /// <summary>
    /// Bugs row 19 (<c>4309-430e</c>, <c>U</c>nlock): when true, a door can be unlocked in any of the four directions; when false, the handler tests only the east-west step <c>[19]</c> and
    /// builds the target from <c>[1]</c> alone (<c>4326-4334</c>), so north and south always answer <c>NO DOOR THERE!</c>.
    /// </summary>
    public bool FixUnlockNorthSouth { get; init; }

    /// <summary>
    /// Bugs row 20 (<c>3683</c>, <c>36b9</c>, <c>3d61</c>, <c>3ff0</c>, <c>401a</c>, <c>4046</c>): when true, a weapon, armour or food count found, stolen or given stops at 99; when false, <c>CLC; ADC AL,1; DAA</c> drops
    /// the carry and 99 wraps to 00.
    /// </summary>
    public bool FixFoundCounterWrap { get; init; }

    /// <summary>
    /// Bugs row 21 (<c>3d8f-3da8</c>, <c>O</c>ffer): when true, the attribute gift adds four times the digit as a decimal sum and stops at 99; when false, four <c>ADC; DAA</c> steps feed each step's carry into the next one
    /// (a stray +1 after a decimal carry) and the last carry is dropped, so a high attribute wraps.
    /// </summary>
    public bool FixOfferAttributeGift { get; init; }
}
