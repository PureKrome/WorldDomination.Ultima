using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // Host-only text (D3): the legend's words for the S and = marks. Monster names are the game's own.
    private const string SecretDoorName = "secret door", FieldName = "force field";
    private const string LegendGap = "  ";

    /// <summary>
    /// The map legend: one entry per letter drawn on the map, the secret door first, then the force field, then each monster type standing on an explored cell of the
    /// player's level, in table order. Empty when the map draws no letters.
    /// </summary>
    /// <param name="shown">The level drawn.</param>
    /// <param name="reveal">The session to reveal from (the <c>mapReveals</c> option), or null.</param>
    /// <returns>The letter, its colour and the name, per entry.</returns>
    internal static IReadOnlyList<(char Letter, int Color, string Name)> MapLegend(OverlayNotebook.MapShown shown, OutSession? reveal)
    {
        bool found = false, hidden = false, field = false;
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                var feature = ShownFeature(shown.Map.At(x, y), reveal is not null);
                found |= feature == DungeonMapFeature.FoundSecretDoor;
                hidden |= feature == DungeonMapFeature.SecretDoor;
                field |= feature == DungeonMapFeature.ForceField;
            }
        }

        List<(char, int, string)> entries = [];
        if (found || hidden)
        {
            entries.Add((SecretLetter, found ? FoundSecretColor : HiddenSecretColor, SecretDoorName));
        }

        if (field)
        {
            entries.Add((FieldLetter, FieldColor, FieldName));
        }

        if (reveal is not null && shown.Position is not null)
        {
            foreach (int type in reveal.DungeonMonsters.Where(m => shown.Map.At(m.X, m.Y) != DungeonMapFeature.Unseen).Select(m => m.Type).Distinct().Order())
            {
                var (letter, color) = MonsterMarks.For(type);
                entries.Add((letter, color, OutSession.DungeonMonsterName(type)));
            }
        }

        return entries;
    }

    /// <summary>Packs legend entries ("K Skeleton") into rows no wider than the given columns, two spaces apart.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="columns">The row width.</param>
    /// <returns>Per row, the parts to draw: column offset, text and colour (the letter in its colour, the name in the text colour).</returns>
    internal static List<List<(int Offset, string Text, int Color)>> PackLegend(IReadOnlyList<(char Letter, int Color, string Name)> entries, int columns)
    {
        List<List<(int Offset, string Text, int Color)>> rows = [];
        List<(int Offset, string Text, int Color)>? row = null;
        int used = 0;
        foreach (var (letter, color, name) in entries)
        {
            string label = Fit(name, columns - 2);
            int width = 2 + label.Length, start = row is null ? 0 : used + LegendGap.Length;
            if (row is null || start + width > columns)
            {
                row = [];
                rows.Add(row);
                start = 0;
            }

            row.Add((start, letter.ToString(), color));
            row.Add((start + 2, label, TextColor));
            used = start + width;
        }

        return rows;
    }
}
