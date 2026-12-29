using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>W</c>ear armour command (<c>cmd_W_wear_armour</c>, <c>43f3-44d3</c>). It prints the menu, reads a digit (<c>2028</c>); a digit of 7 or more becomes 0 (SKIN, <c>444b-4451</c>), so any such key takes the armour
/// off. The name is entry <c>digit + 0x1d</c> (<c>508c</c>). Armour 0 needs no count; any other needs a count above 0 in the array at <c>[96]</c> (<c>4463-4472</c>, then <c>NOT OWNED!</c> and the beep). The armour
/// must also fit the strength: <c>digit * 8</c> (a byte) has to be below strength <c>[4b]</c> (<c>4484-448d</c>, plain bytes although strength is packed BCD); otherwise <c>THOU ART NOT STRONG ENOUGH TO WEAR!</c>
/// (no beep). Success prints <c>READY.</c> (the text says READY, not WORN) and stores the armour in <c>[62]</c>. The digit key is the host's. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class WearArmourCommand
{
    /// <summary>The menu at <c>43f6</c>.</summary>
    public const string Menu = "WEAR ARMOUR:\n1-CLOTH, 2-LEATHER, 3-CHAIN,\n4-PLATE, 5-REFLECT, 6-POWER,\nWHICH? ";

    /// <summary>The text at <c>4475</c>.</summary>
    public const string NotOwned = " NOT OWNED!";

    /// <summary>The text at <c>4496</c>.</summary>
    public const string NotStrong = " <-THOU ART NOT\nSTRONG ENOUGH TO WEAR!";

    /// <summary>The text at <c>44c3</c>.</summary>
    public const string Ready = " READY.";

    private const int WeightFactor = 8;

    /// <summary>Wears the armour of the digit key the host read (<paramref name="digit"/> is 0-9).</summary>
    public static CommandResult Run(OverworldState state, int digit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfNegative(digit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digit, 9);
        int armour = digit >= GearNames.Armour.Count ? 0 : digit;
        string text = Menu + (char)('0' + digit) + "\n" + GearNames.Armour[armour];
        byte[] record = state.PlayerBytes;
        if (armour != 0 && record[CommandOffsets.Armour + armour] == 0)
        {
            return new CommandResult(text + NotOwned, CommandEnd.Completed);
        }

        if ((byte)(armour * WeightFactor) >= record[CommandOffsets.Strength])
        {
            return new CommandResult(text + NotStrong, CommandEnd.Completed);
        }

        record[CommandOffsets.WornArmour] = (byte)armour;
        return new CommandResult(text + Ready, CommandEnd.Completed);
    }
}
