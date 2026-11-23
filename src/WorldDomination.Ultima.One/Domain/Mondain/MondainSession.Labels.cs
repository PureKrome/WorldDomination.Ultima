namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    /// <summary>The status label printed at column 31, row 21 (45a3 prints the string at DS:0cba).</summary>
    public string HitsLabel => Text(MondainText.LabelHits);

    /// <summary>The status label printed at column 31, row 22 (DS:0cc0).</summary>
    public string FoodLabel => Text(MondainText.LabelFood);

    /// <summary>The status label printed at column 31, row 23 (DS:0cc6).</summary>
    public string ExperienceLabel => Text(MondainText.LabelExperience);

    /// <summary>The status label printed at column 31, row 24 (DS:0ccc).</summary>
    public string CoinLabel => Text(MondainText.LabelCoin);

    /// <summary>The title 418a draws on the Ready menu border (DS:0c72).</summary>
    public string ReadyTitle => Text(MondainText.ReadyTitle);

    /// <summary>
    /// One row of the Ready list (420b): the letter of the item's slot, the separator at DS:0c7a, then the name.
    /// Returns null if the item is not owned.
    /// </summary>
    public string? ReadyLine(MondainEquipment equipment, int index) =>
        ReadyOption(equipment, index) is { } name
            ? (char)('a' + index) + Text(MondainText.ReadyItemSeparator) + name
            : null;
}
