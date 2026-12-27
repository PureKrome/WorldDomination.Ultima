using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The fields a player may edit (U1-18) and the bounds each one is offered with. The owner's answers on #143 chose the fields (stats, race,
/// class, sex, gold, food and inventory, then hit points and gems on 2026-12-27); auto-decision #143 option a limits each to a bound the original EXEs enforce, and #165 traced them.
/// Every <see cref="CharacterField.Source"/> names the listing addresses (OUT, GEN, SPACE, MONDAIN, segment <c>1000</c>). Not offered, for lack
/// of a request or of a traced bound: experience, vehicles, quests, position, the sound flag, the object table, the name and
/// the seed word (docs/ultima1/auto-decisions.md, #165). Element 0 of every owned array is -1 in a real save and is never edited.
/// </summary>
public static class CharacterFields
{
    // The sex values 0 and 1 as GEN stores them (1000:0a21 to 1000:0a3d); the names are the Z)tats words (OUT DS:398d, DS:3994).
    private static readonly string[] SexNames = ["Male", "Female"];

    private const string RaceSource = "GEN 1000:08bc..08c4 (the race prompt accepts A to D, 0 to 3)";
    private const string ClassSource = "GEN 1000:0b53..0b5b (the class prompt accepts A to D, 0 to 3)";
    private const string SexSource = "GEN 1000:0a21..0a3d (the sex prompt accepts A or B, 0 or 1)";
    private const string StatMaximum = "max 99: OUT 1000:1b75, 1000:51e9 and 1000:76a3 cap an attribute at 99";
    private const string CoinsSource = "min 0: OUT 1000:1c10 refuses a spend above the coins held; max 9999: OUT 1000:0774 (award_coins) and 1000:bdc3 "
        + "(redraw), SPACE 1000:640c, MONDAIN 1000:4573 clamp coins to 9999";
    private const string FoodSource = "min 1: OUT 1000:8e96 (food at 0 or below is death; the redraw 1000:bd20 clamps below zero to 0); "
        + "max 9999: OUT 1000:bd2b, SPACE 1000:6374, MONDAIN 1000:44d3 clamp food to 9999";

    private const string HitPointsSource = "min 1: OUT 1000:bc8f stores 0 over a negative total and the main loop treats hit points below 1 as death; "
        + "max 9999: OUT 1000:bc8f (CMP [3a8e],270f; MOV [3a8e],270f) writes the clamp back to the record";
    private const string GemSource = "min 0: OUT 1000:bee7 (Z)tats) skips a gem count of 0 and cmd_board needs every count above 0; "
        + "max 99: OUT 1000:7738 (INC [3ac4] and its siblings) has no cap, so 99 is the owner's port choice (2026-12-27)";

    private static readonly int[] StatOffsets = [0x18, 0x1a, 0x1c, 0x1e, 0x20, 0x22];
    private static readonly int[] StatMinimums = [5, 10, 10, 10, 5, 10];
    private static readonly string[] StatMinimumSources =
    [
        "min 5: GEN 1000:0e32 stops an allocated attribute at 10 and the Bobbit penalty (1000:0933, SUB [0a48],5) takes 5 from Strength; ",
        "min 10: GEN 1000:0e32 stops an allocated attribute at 10; ",
        "min 10: GEN 1000:0e32 stops an allocated attribute at 10; ",
        "min 10: GEN 1000:0e32 stops an allocated attribute at 10; ",
        "min 5: OUT 1000:6324..6330 (the courtesan) never lets Wisdom fall below 5; ",
        "min 10: GEN 1000:0e32 stops an allocated attribute at 10; "
    ];

    /// <summary>Gets every editable field, in menu order.</summary>
    public static IReadOnlyList<CharacterField> All { get; } = Build();

    /// <summary>Finds a field by <see cref="CharacterField.Id"/>, ignoring case.</summary>
    /// <param name="id">The key.</param>
    /// <returns>The field, or null when there is none.</returns>
    public static CharacterField? Find(string id) =>
        All.FirstOrDefault(field => string.Equals(field.Id, id, StringComparison.OrdinalIgnoreCase));

    private static List<CharacterField> Build()
    {
        var fields = new List<CharacterField>
        {
            new("race", "Race", CharacterFieldGroup.Identity, 0x10, 0, OutData.RaceNames.Count - 1, RaceSource, OutData.RaceNames),
            new("class", "Class", CharacterFieldGroup.Identity, 0x12, 0, OutData.ClassNames.Count - 1, ClassSource, OutData.ClassNames),
            new("sex", "Sex", CharacterFieldGroup.Identity, 0x14, 0, 1, SexSource, SexNames)
        };
        for (int i = 0; i < StatOffsets.Length; i++)
        {
            string name = OutData.AttributeNames[i + 1];
            fields.Add(new(name.ToLowerInvariant(), name, CharacterFieldGroup.Attributes, StatOffsets[i], StatMinimums[i], 99,
                StatMinimumSources[i] + StatMaximum));
        }

        fields.Add(new("hitpoints", "Hit points", CharacterFieldGroup.Supplies, 0x16, 1, 9999, HitPointsSource));
        fields.Add(new("coins", "Coins (copper pence)", CharacterFieldGroup.Supplies, 0x24, 0, 9999, CoinsSource));
        fields.Add(new("food", "Food", CharacterFieldGroup.Supplies, 0x28, 1, 9999, FoodSource));
        for (int gem = 0; gem < OutData.GemNames.Count; gem++)
        {
            fields.Add(new($"gem.{gem}", OutData.GemNames[gem], CharacterFieldGroup.Gems, 0x4c + 2 * gem, 0, 99, GemSource));
        }

        AddOwned(fields, CharacterItemKind.Armour, OutData.ArmourNames, "armour", 0x54,
            "OUT 1000:5da0 and 1000:6b73 stop adding armour at 255; min 0: OUT 1000:1ff4..2029 use armour only while the count is not 0");
        AddOwned(fields, CharacterItemKind.Weapon, OutData.WeaponNames, "weapon", 0x60,
            "OUT 1000:1b9e, 1000:5ca9 and 1000:67b8 stop adding a weapon at 255; min 0: OUT 1000:25bc..25d0 use a weapon only while the count is not 0");
        AddOwned(fields, CharacterItemKind.Spell, OutData.SpellNames, "spell", 0x80,
            "OUT 1000:6daa stops adding a spell at 255; min 0: OUT 1000:1a6d..1a98 cast a spell only while the count is not 0");
        AddReadied(fields, CharacterItemKind.Weapon, "weapon", 0x2a, OutData.WeaponNames, "1000:bb99 (the weapon list, 16 entries)");
        AddReadied(fields, CharacterItemKind.Armour, "armour", 0x2e, OutData.ArmourNames, "1000:bbc6 (the armour list, 6 entries)");
        AddReadied(fields, CharacterItemKind.Spell, "spell", 0x2c, OutData.SpellNames, "1000:bbf3 (the spell list, 11 entries)");
        return fields;
    }

    private static void AddOwned(List<CharacterField> fields, CharacterItemKind kind, IReadOnlyList<string> names, string key, int start, string source)
    {
        for (int index = 1; index < names.Count; index++)
        {
            fields.Add(new(
                $"{key}.{index}",
                $"{names[index]} owned",
                CharacterFieldGroup.Owned,
                start + 2 * index,
                0,
                255,
                $"max 255: {source}",
                Item: kind,
                ItemIndex: index));
        }
    }

    private static void AddReadied(List<CharacterField> fields, CharacterItemKind kind, string key, int offset, IReadOnlyList<string> names, string list)
    {
        fields.Add(new(
            $"readied.{key}",
            $"Readied {key}",
            CharacterFieldGroup.Readied,
            offset,
            0,
            names.Count - 1,
            $"OUT 1000:ba63 (cmd_ready) takes only an index inside the list (1000:bb4a..bb51) that is owned (1000:bb6a), called from {list}",
            names,
            kind,
            IsReadied: true));
    }
}
