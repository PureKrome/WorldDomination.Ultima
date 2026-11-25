using System.Globalization;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The text of the save slot details panel. Game wording is the verbatim OUT string at its DS offset (the Z)tats header and coin
/// labels, the status bar labels, the item names, the death line); the few host-only labels (D3 in bugs_and_differences.md) are
/// marked below. Lines are logical, with no width limit; the host wraps them.
/// </summary>
public static class SlotDetailText
{
    // OUT status bar labels, DS:26c6, DS:26cc, DS:26d2.
    private const string HitsLabel = "Hits:", FoodLabel = "Food:", ExperienceLabel = "Exp.:";

    // Host-only labels (D3): no DOS counterpart.
    private const string WeaponsLabel = "Weapons: ", ArmourLabel = "Armour: ", SpellsLabel = "Spells: ", GemsLabel = "Gems: ";
    private const string QuestsLabel = "Quests: ", SavedLabel = "Saved: ", AliveText = "Alive", EmptyText = "(empty)", UnusablePrefix = "Unusable: ";

    /// <summary>The one-line entry for a slot in the list: the slot number, then the name and race and class, or why there is none.</summary>
    /// <param name="summary">The slot.</param>
    /// <returns>The list text.</returns>
    public static string ListEntry(SlotSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        string head = summary.Slot.ToString(CultureInfo.InvariantCulture) + OutStatsPage.Separator;
        return summary.State switch
        {
            SlotState.Usable => head + Describe(summary.Character!),
            SlotState.Unusable => head + UnusablePrefix + summary.Problem,
            _ => head + EmptyText
        };
    }

    /// <summary>The detail lines for a slot: none for an empty slot, the roster problem for an unusable one.</summary>
    /// <param name="summary">The slot.</param>
    /// <returns>The lines, top to bottom.</returns>
    public static IReadOnlyList<string> DetailLines(SlotSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if (summary.State == SlotState.Empty)
        {
            return [];
        }

        if (summary.Character is not { } character)
        {
            return [UnusablePrefix + summary.Problem, .. Saved(summary)];
        }

        var (gold, silver, copper) = character.CoinParts;
        var lines = new List<string>
        {
            OutStatsPage.PlayerLabel + character.Name,
            Describe(character, withName: false),
            Invariant($"{HitsLabel} {character.HitPoints}  {FoodLabel} {character.Food}  {ExperienceLabel} {character.Experience}"),
            Invariant($"{OutStatsPage.Gold} {gold}  {OutStatsPage.Silver} {silver}  {OutStatsPage.Copper} {copper}"),
            Stat(character, 0, 1, 2),
            Stat(character, 3, 4, 5)
        };
        AddItems(lines, WeaponsLabel, character.Weapons);
        AddItems(lines, ArmourLabel, character.Armour);
        AddItems(lines, SpellsLabel, character.Spells);
        AddItems(lines, GemsLabel, character.Gems);
        lines.Add(Invariant($"{QuestsLabel}{character.QuestsDone} done, {character.QuestsInProgress} in progress"));
        lines.Add(character.IsAlive ? AliveText : character.Name + OutText.ThouArtDead);
        lines.AddRange(Saved(summary));
        return lines;
    }

    // The Z)tats header line (bfe6): "A Level " level sex race " " class, with the DS:3984 and DS:398d / DS:3994 pieces.
    private static string Describe(SlotCharacter character, bool withName = true)
    {
        string sex = character.IsFemale ? OutStatsPage.Female : OutStatsPage.Male;
        string kind = Invariant($"{OutStatsPage.LevelLabel}{character.Level}{sex}{character.Race} {character.Class}");
        return withName ? character.Name + "  " + kind : kind;
    }

    // Stats in record order are strength, agility, stamina, charisma, wisdom, intelligence; AttributeNames has Hit Points first.
    private static string Stat(SlotCharacter character, params int[] indices) =>
        string.Join("  ", indices.Select(index => Invariant($"{OutData.AttributeNames[index + 1]} {character.Stats[index]}")));

    private static void AddItems(List<string> lines, string label, IReadOnlyList<SlotItem> items)
    {
        if (items.Count > 0)
        {
            lines.Add(label + string.Join(", ", items.Select(item => Invariant($"{item.Name} {item.Count}"))));
        }
    }

    private static IEnumerable<string> Saved(SlotSummary summary) =>
        summary.Modified is { } modified
            ? [SavedLabel + modified.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)]
            : [];

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
