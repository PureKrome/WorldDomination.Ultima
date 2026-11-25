using System.Globalization;
using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>How a line of the "Creation info" page is coloured.</summary>
internal enum CreationLineKind
{
    Title,
    Heading,
    Text,
    Selected,
    Note
}

/// <summary>One drawn line of the "Creation info" page.</summary>
/// <param name="Text">The text, already fitted to the panel.</param>
/// <param name="Kind">How it is coloured.</param>
internal sealed record CreationLine(string Text, CreationLineKind Kind);

/// <summary>
/// What the "Creation info" page shows (enhancement 4, #175), worked out from the running <see cref="GenCreation"/> without changing it:
/// the points left, the attributes now, what the selected attribute does in play, and what each race and class would give. The numbers and
/// formulas come from <see cref="CreationInfo"/>, where each is tied to its listing address; the words around them are host-only text listed in D3.
/// </summary>
internal static class OverlayCreation
{
    /// <summary>The page title and its key help (host-only, D3).</summary>
    internal const string TitleText = "CHARACTER CREATION INFO", StatHelp = "Up/Down: look at another attribute", CloseHelp = "Esc or ~: close and continue";

    /// <summary>The short column heads for the six attributes (host-only, D3).</summary>
    internal const string ShortHeads = "Str Agi Sta Cha Wis Int";

    private const int NameColumns = 13, ValueColumns = 3;

    /// <summary>The lines of the page for the creation's current step; <paramref name="stat"/> is the attribute being read in the allocation step.</summary>
    internal static IReadOnlyList<CreationLine> Lines(GenCreation creation, int stat)
    {
        ArgumentNullException.ThrowIfNull(creation);
        List<CreationLine> lines = [new(TitleText, CreationLineKind.Title), new(string.Empty, CreationLineKind.Text)];
        bool allocating = creation.Step == GenCreationStep.Allocation;
        int selected = Math.Clamp(stat, 0, CreationInfo.AttributeCount - 1);
        lines.Add(new(allocating ? $"Points left to distribute: {creation.PointsRemaining}" : StepText(creation.Step), CreationLineKind.Heading));
        var attributes = creation.Attributes;
        for (int i = 0; i < attributes.Length; i++)
        {
            string name = GenName(i);
            string marker = allocating && i == selected ? "> " : "  ";
            lines.Add(new(marker + name.PadRight(NameColumns) + attributes[i].ToString(CultureInfo.InvariantCulture).PadLeft(ValueColumns), allocating && i == selected ? CreationLineKind.Selected : CreationLineKind.Text));
        }

        if (allocating)
        {
            lines.Add(new(string.Empty, CreationLineKind.Text));
            lines.Add(new($"{GenName(selected)} in play:", CreationLineKind.Heading));
            AddEffects(lines, CreationInfo.ForAttribute(selected), skip: 0);
        }

        if (creation.RaceIndex is null && creation.Step is GenCreationStep.Allocation or GenCreationStep.Race)
        {
            AddChoices(lines, "Race: attributes after each choice", CreationInfo.RaceCount, creation, race: true);
        }

        if (creation.SexIndex is null && creation.Step == GenCreationStep.Sex)
        {
            lines.Add(new(string.Empty, CreationLineKind.Text));
            lines.Add(new("Sex", CreationLineKind.Heading));
            for (int sex = 0; sex < CreationInfo.SexCount; sex++)
            {
                AddEffects(lines, CreationInfo.ForSex(sex), skip: 0);
            }
        }

        if (creation.ClassIndex is null && creation.Step is GenCreationStep.Allocation or GenCreationStep.Class)
        {
            AddChoices(lines, "Class: attributes after each choice", CreationInfo.ClassCount, creation, race: false);
            if (creation.Step == GenCreationStep.Class)
            {
                for (int choice = 0; choice < CreationInfo.ClassCount; choice++)
                {
                    AddEffects(lines, CreationInfo.ForClass(choice), skip: 1);
                }
            }
        }

        if (creation.Step is GenCreationStep.Name or GenCreationStep.Confirmation)
        {
            AddChosen(lines, creation);
        }

        lines.Add(new(string.Empty, CreationLineKind.Text));
        if (allocating)
        {
            lines.Add(new(StatHelp, CreationLineKind.Note));
        }

        lines.Add(new(CloseHelp, CreationLineKind.Note));
        return lines;
    }

    private static string GenName(int attribute) => CreationInfo.AttributeName(attribute);

    private static string StepText(GenCreationStep step) => step switch
    {
        GenCreationStep.Race => "Choosing a race",
        GenCreationStep.Sex => "Choosing a sex",
        GenCreationStep.Class => "Choosing a class",
        GenCreationStep.Name => "Entering a name",
        GenCreationStep.Confirmation => "Ready to save",
        _ => "Character creation"
    };

    // Each effect is one wrapped bullet that ends with the listing address it comes from.
    private static void AddEffects(List<CreationLine> lines, IReadOnlyList<CreationExplanation> effects, int skip)
    {
        foreach (var effect in effects.Skip(skip))
        {
            bool first = true;
            foreach (string text in FrameComposer.WrapText($"{effect.Text} ({effect.Address})", FrameComposer.InnerWidth - 2))
            {
                lines.Add(new((first ? "- " : "  ") + text, CreationLineKind.Text));
                first = false;
            }
        }
    }

    // One row per choice: the attributes the creation would have after it, and where the bonus is in GEN.
    private static void AddChoices(List<CreationLine> lines, string heading, int count, GenCreation creation, bool race)
    {
        lines.Add(new(string.Empty, CreationLineKind.Text));
        lines.Add(new(heading, CreationLineKind.Heading));
        lines.Add(new(new string(' ', 12) + ShortHeads, CreationLineKind.Note));
        for (int choice = 0; choice < count; choice++)
        {
            int[] result = race
                ? CreationInfo.Resulting(creation.Attributes, choice, null)
                : CreationInfo.Resulting(creation.Attributes, null, choice);
            string address = (race ? CreationInfo.ForRace(choice) : CreationInfo.ForClass(choice))[0].Address;
            string values = string.Join(' ', result.Select(value => value.ToString(CultureInfo.InvariantCulture).PadLeft(ValueColumns - 1)));
            lines.Add(new((race ? CreationInfo.RaceChoice(choice) : CreationInfo.ClassChoice(choice)).PadRight(12) + values + "  " + address, CreationLineKind.Text));
        }
    }

    // After the choices are made: what the chosen race, sex and class do, each with its address.
    private static void AddChosen(List<CreationLine> lines, GenCreation creation)
    {
        lines.Add(new(string.Empty, CreationLineKind.Text));
        if (creation.RaceIndex is int race)
        {
            AddEffects(lines, CreationInfo.ForRace(race), skip: 0);
        }

        if (creation.SexIndex is int sex)
        {
            AddEffects(lines, CreationInfo.ForSex(sex), skip: 0);
        }

        if (creation.ClassIndex is int characterClass)
        {
            AddEffects(lines, CreationInfo.ForClass(characterClass), skip: 0);
        }
    }
}
