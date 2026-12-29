using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>Z</c>tatus command (<c>cmd_Z_ztatus</c>, <c>4568-48ca</c>): the text-mode screen with the character's name, gear, attributes and everything carried. It reads the record and changes
/// nothing; the host shows the blocks, waits for a key and returns to the map, and the turn passes (<c>0a33</c>). The window is <see cref="Width"/> wide with a margin of <see cref="LeftMargin"/>,
/// so long lists wrap as <c>put_char</c> does. The names come from <c>NameTable</c>, numbered as the original numbers them (docs/ultima2/bugs_and_differences.md, row 11).
/// Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class ZtatusCommand
{
    /// <summary>The left margin <c>[54f]</c> (<c>456b</c>), also the first cursor column (<c>4570</c>).</summary>
    public const int LeftMargin = 1;

    /// <summary>The window width <c>[31]</c> (<c>4575</c>): the last column a character is written to.</summary>
    public const int Width = 0x26;

    // File offsets (DS address minus 0x36) not already in CommandOffsets.
    private const int Sex = 0x10;
    private const int Class = 0x11;
    private const int Race = 0x12;
    private const int ReadiedSpell = 0x2d;
    private const int Tools = 0x30;
    private const int Level = 0x20;
    private const int Spells = 0x80;

    // The counts the lists walk: weapons 1-9, armour 1-6, spells 1-9 and items 0-15.
    private const int WeaponEnd = 10;
    private const int ArmourEnd = 7;
    private const int SpellEnd = 10;
    private const int ItemEnd = 16;

    private const byte Male = (byte)'M';

    // Item 3 is BOOTS, already plural (487a).
    private const int Boots = 3;

    // Column and row of the six attributes, in record order from [4b] (4679-4736); their names follow each other in the table.
    private static readonly (int Column, int Row)[] Attributes = [(1, 6), (2, 7), (16, 6), (15, 7), (30, 6), (29, 7)];

    /// <summary>The screen, in the order the original prints it.</summary>
    public static IReadOnlyList<ZtatusBlock> Run(PlayerRecord character)
    {
        ArgumentNullException.ThrowIfNull(character);
        byte[] record = character.ToBytes();
        var blocks = new List<ZtatusBlock>
        {
            new(LeftMargin, 0, Header(character.Name, record)),
            new(29, 3, "TORCHES-" + Bcd(record[CommandOffsets.Torches])),
            new(1, 4, "  ARMOUR-" + NameTable.Entry(NameTable.Armour, record[CommandOffsets.WornArmour])),
            new(32, 4, "KEYS-" + Bcd(record[CommandOffsets.Keys])),
            new(4, 5, "SPELL-" + NameTable.Entry(NameTable.Spells, record[ReadiedSpell])),
            new(31, 5, "TOOLS-" + Bcd(record[Tools])),
        };
        for (int i = 0; i < Attributes.Length; i++)
        {
            var (column, row) = Attributes[i];
            blocks.Add(new(column, row, NameTable.Entry(NameTable.Attributes, i) + "-" + Bcd(record[CommandOffsets.Strength + i])));
        }

        blocks.Add(new(1, 9, "WEAPONS: " + Carried(record, CommandOffsets.Weapons, 1, WeaponEnd, n => NameTable.Entry(NameTable.Weapons, n) + "S")));
        blocks.Add(new(1, 12, "ARMOUR: " + Carried(record, CommandOffsets.Armour, 1, ArmourEnd, n => NameTable.Entry(NameTable.Armour, n))));
        blocks.Add(new(1, 14, "SPELLS: " + Carried(record, Spells, 1, SpellEnd, n => NameTable.Entry(NameTable.Spells, n) + "S")));
        blocks.Add(new(1, 18, "ITEMS: " + Carried(record, CommandOffsets.Items, 0, ItemEnd, n => NameTable.Entry(NameTable.Items, n) + (n == Boots ? string.Empty : "S"))));
        return blocks;
    }

    // 457d-45d7: the name, the level line and, two lines down, the readied weapon.
    private static string Header(string name, byte[] record) =>
        name + "\nA LEVEL " + Bcd(record[Level]) + " " + (record[Sex] == Male ? "MALE" : "FEMALE") + " " + NameTable.Entry(NameTable.Races, record[Race])
        + " " + NameTable.Entry(NameTable.Classes, record[Class]) + "\n\n  WEAPON-" + NameTable.Entry(NameTable.Weapons, record[CommandOffsets.ReadiedWeapon]);

    // 4755-4791 and the three loops after it: NAME-NN and a space for every count that is not zero.
    private static string Carried(byte[] record, int counts, int first, int end, Func<int, string> name)
    {
        var text = new StringBuilder();
        for (int n = first; n < end; n++)
        {
            if (record[counts + n] != 0)
            {
                text.Append(name(n)).Append('-').Append(Bcd(record[counts + n])).Append(' ');
            }
        }

        return text.ToString();
    }

    // print_bcd_byte (53b5): each nibble with 0x30 set.
    private static string Bcd(byte value) => string.Create(2, value, static (chars, bcd) =>
    {
        chars[0] = (char)('0' | (bcd >> 4));
        chars[1] = (char)('0' | (bcd & 0x0f));
    });
}
