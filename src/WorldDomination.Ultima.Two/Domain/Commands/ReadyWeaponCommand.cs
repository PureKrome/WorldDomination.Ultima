using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>R</c>eady weapon command (<c>cmd_R_ready_weapon</c>, <c>3e50-3f24</c>). It prints the menu, reads a digit (<c>2028</c>, which echoes it and a new line) and prints the weapon name (<c>508c</c>, entry
/// <c>digit + 0x13</c>). Weapon 0 (HANDS) needs no count; any other weapon needs a count above 0 in the array at <c>[76]</c> (<c>3eb3-3ec2</c>, then <c>NOT OWNED!</c> and the beep). The weapon must also fit the
/// agility: <c>digit * 8</c> (a byte) has to be below agility <c>[4c]</c> (<c>3ed4-3ee1</c>), both taken as plain bytes although agility is packed BCD; otherwise <c>THOU ART NOT AGILE ENOUGH TO WIELD!</c>
/// (no beep). Success prints <c>READY.</c> and stores the weapon in <c>[61]</c>. The digit key is the host's. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class ReadyWeaponCommand
{
    /// <summary>The menu at <c>3e53</c>, up to and including the space before the digit is read.</summary>
    public const string Menu = "READY WEAPON:\n1-DA, 2-MA, 3-AX, 4-BO,\n5-SW, 6-GR, 7-LI, 8-PH.\n9-QU, WHICH? ";

    /// <summary>The text at <c>3ec5</c>.</summary>
    public const string NotOwned = " NOT OWNED!";

    /// <summary>The text at <c>3ee6</c>.</summary>
    public const string NotAgile = " <-THOU ART NOT \nAGILE ENOUGH TO WIELD!";

    /// <summary>The text at <c>3f14</c>.</summary>
    public const string Ready = " READY.";

    /// <summary>The number of weapons, 0-9.</summary>
    public const int WeaponCount = 10;

    private const int WeightFactor = 8;

    /// <summary>Readies the weapon of the digit key the host read (<paramref name="digit"/> is 0-9).</summary>
    public static CommandResult Run(OverworldState state, int digit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfNegative(digit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(digit, WeaponCount);
        string text = Menu + (char)('0' + digit) + "\n" + GearNames.Weapons[digit];
        byte[] record = state.PlayerBytes;
        if (digit != 0 && record[CommandOffsets.Weapons + digit] == 0)
        {
            return new CommandResult(text + NotOwned, CommandEnd.Beeped);
        }

        // 3ed4-3ee1: three ADD AL,AL on the digit, then CMP with [4c]; the carry (digit * 8 below agility) is the success.
        if ((byte)(digit * WeightFactor) >= record[CommandOffsets.Agility])
        {
            return new CommandResult(text + NotAgile, CommandEnd.Completed);
        }

        record[CommandOffsets.ReadiedWeapon] = (byte)digit;
        return new CommandResult(text + Ready, CommandEnd.Completed);
    }
}
