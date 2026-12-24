using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>Z</c>tatus command (<c>cmd_Z_ztatus</c>, <c>4568-48ca</c>): the text-mode screen with the character's name, gear, attributes and everything carried. It reads the record and changes
/// nothing; the host shows the blocks, waits for a key and returns to the map, and the turn passes (<c>0a33</c>). The window is <see cref="Width"/> wide with a margin of <see cref="LeftMargin"/>,
/// so long lists wrap as <c>put_char</c> does. An index outside its name table prints nothing: the original would print bytes of the EXE (docs/bugs_and_differences.md, row 11).
/// Evidence: docs/exe/ULTIMAII-commands.md.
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

    private const byte Male = (byte)'M';

    // Item 3 is BOOTS, already plural (487a).
    private const int Boots = 3;

    private static readonly string[] Races = ["HUMAN", "ELF", "DWARF", "HOBBIT"];
    private static readonly string[] Classes = ["FIGHTER", "CLERIC", "WIZARD", "THIEF"];

    private static readonly string[] Items =
    [
        "RING", "WAND", "STAFF", "BOOTS", "CLOAK", "HELM", "GEM", "ANKH", "RED GEM", "SKULL KEY", "GREEN GEM", "BRASS BUTTON", "BLUE TASSLE", "STRANGE COIN", "GREEN IDOL", "TRI-LITHIUM",
    ];

    // Label, column and row of the six attributes, in record order from [4b] (4679-4736).
    private static readonly (string Name, int Column, int Row)[] Attributes =
    [
        ("STRENGTH", 1, 6), ("AGILITY", 2, 7), ("STAMINA", 16, 6), ("CHARISMA", 15, 7), ("WISDOM", 30, 6), ("INTELL.", 29, 7),
    ];

    /// <summary>The screen, in the order the original prints it.</summary>
    public static IReadOnlyList<ZtatusBlock> Run(PlayerRecord character)
    {
        ArgumentNullException.ThrowIfNull(character);
        byte[] record = character.ToBytes();
        var blocks = new List<ZtatusBlock>
        {
            new(LeftMargin, 0, Header(character.Name, record)),
            new(29, 3, "TORCHES-" + Bcd(record[CommandOffsets.Torches])),
            new(1, 4, "  ARMOUR-" + Entry(GearNames.Armour, record[CommandOffsets.WornArmour])),
            new(32, 4, "KEYS-" + Bcd(record[CommandOffsets.Keys])),
            new(4, 5, "SPELL-" + SpellName(record[ReadiedSpell])),
            new(31, 5, "TOOLS-" + Bcd(record[Tools])),
        };
        for (int i = 0; i < Attributes.Length; i++)
        {
            var (name, column, row) = Attributes[i];
            blocks.Add(new(column, row, name + "-" + Bcd(record[CommandOffsets.Strength + i])));
        }

        blocks.Add(new(1, 9, "WEAPONS: " + Carried(record, CommandOffsets.Weapons, 1, GearNames.Weapons.Count, n => GearNames.Weapons[n] + "S")));
        blocks.Add(new(1, 12, "ARMOUR: " + Carried(record, CommandOffsets.Armour, 1, GearNames.Armour.Count, n => GearNames.Armour[n])));
        blocks.Add(new(1, 14, "SPELLS: " + Carried(record, Spells, 1, TalkTexts.SpellNames.Count + 1, n => TalkTexts.SpellNames[n - 1] + "S")));
        blocks.Add(new(1, 18, "ITEMS: " + Carried(record, CommandOffsets.Items, 0, Items.Length, n => n == Boots ? Items[n] : Items[n] + "S")));
        return blocks;
    }

    // 457d-45d7: the name, the level line and, two lines down, the readied weapon.
    private static string Header(string name, byte[] record) =>
        name + "\nA LEVEL " + Bcd(record[Level]) + " " + (record[Sex] == Male ? "MALE" : "FEMALE") + " " + Entry(Races, record[Race]) + " " + Entry(Classes, record[Class])
        + "\n\n  WEAPON-" + Entry(GearNames.Weapons, record[CommandOffsets.ReadiedWeapon]);

    private static string SpellName(byte spell) => spell == 0 ? "NONE" : Entry(TalkTexts.SpellNames, spell - 1);

    private static string Entry(IReadOnlyList<string> table, int index) => index >= 0 && index < table.Count ? table[index] : string.Empty;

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
