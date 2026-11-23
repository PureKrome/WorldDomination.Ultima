using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// Data segment offsets of OUT.EXE message strings and the small text helpers around them. The strings are read
/// from the executable at runtime (decision U1-16); only their offsets are kept here.
/// </summary>
internal static class OutText
{
    internal const int Exclaim = 0x18d, Copper = 0x192, Silver = 0x19c, Gold = 0x1a5, ThouDostFind = 0x1c7;
    internal const int HitPrefix = 0x1ac, DamageSuffix = 0x1d8, Missed = 0x1e1;
    internal const int YouFind = 0xb82, ThouDostGain = 0xb8d, NoEffect = 0xb9d;
    internal const int AttackedBy = 0x16f0, ArmorDestroyed = 0x16fd, GremlinStole = 0x170e, MentalAttack = 0x1729;
    internal const int ReadyPrompt = 0x26a3, ReadyNothing = 0x26be, ReadyWeapon = 0x2689, ReadyArmour = 0x2692, ReadySpell = 0x269b;
    internal const int ThiefStole = 0x1738, ArticleN = 0x1746, Mimic = 0x85d, Coffin = 0x2e1, Chest = 0x2e8;

    /// <summary>The blocked_message pointer table at DS:37ae; index 5 is "Blocked by a".</summary>
    internal const int BlockedTable = 0x37ae, BlockedByMonster = 5;

    /// <summary>The attribute name pointer table at DS:28aa, indexed by the DS:3708 selector.</summary>
    internal const int AttributeNames = 0x28aa;

    /// <summary>The weapon name pointer table at DS:277e used by the Ready menu and the thief.</summary>
    internal const int WeaponNames = 0x277e;

    /// <summary>OUT 1000:b900: whether the first character is A, E, I, O or U.</summary>
    internal static bool IsVowel(string name) =>
        name.Length > 0 && char.ToUpperInvariant(name[0]) is 'A' or 'E' or 'I' or 'O' or 'U';

    /// <summary>
    /// OUT 1000:0761 with a zero column: the coin breakdown printed after an inline prefix. Copper (units),
    /// silver (tens digit) and gold (thousands) are paired two to a line, the first after the prefix.
    /// </summary>
    internal static List<string> CoinLines(OutExecutable executable, string prefix, int coins)
    {
        var lines = new List<string>();
        string line = prefix;
        bool open = true;
        int copper = coins % 10, silver = coins % 100 / 10, gold = coins / 1000;
        (int Value, int Width, int Label)[] parts = [(copper, 1, Copper), (silver, 2, Silver), (gold, 2, Gold)];
        foreach (var (value, width, label) in parts)
        {
            if (value == 0)
            {
                continue;
            }

            line += value.ToString(CultureInfo.InvariantCulture).PadLeft(width) + executable.TextAt(label);
            if (open)
            {
                lines.Add(line);
                line = "";
                open = false;
            }
            else
            {
                open = true;
            }
        }

        if (open && (line.Length > 0 || lines.Count == 0))
        {
            lines.Add(line);
        }

        return lines;
    }
}
