using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Gen;

public sealed class GenText
{
    private readonly string _separator = GenData.RosterSeparator;
    private readonly string _selectionHeading = GenData.SelectionHeading;
    private readonly ScreenText[] _menu;
    private readonly ScreenText[] _empty;
    private readonly ScreenText[] _selection;
    private readonly ScreenText[] _loading;
    private readonly ScreenText[] _replacement;
    private readonly ScreenText[] _allocation;
    private readonly ScreenText[] _race;
    private readonly ScreenText[] _sex;
    private readonly ScreenText[] _class;
    private readonly ScreenText _namePrompt;
    private readonly ScreenText _savePrompt;
    private readonly ScreenText _creationHeading;
    private readonly ScreenText _replacementHeading;
    private readonly ScreenText _saveError;
    private readonly ScreenText _returnPrompt;
    private readonly byte _normal;
    private readonly byte _accent;

    public GenText(VideoAdapter adapter)
    {
        _normal = adapter == VideoAdapter.Cga ? (byte)3 : (byte)15;
        byte accent = _accent = adapter == VideoAdapter.Cga ? _normal : (byte)11;
        byte error = adapter == VideoAdapter.Cga ? (byte)1 : (byte)12;
        _menu =
        [
            new(12, 6, GenData.MenuTitle1, _normal),
            new(14, 9, GenData.MenuTitle2, _normal),
            new(14, 10, GenData.MenuTitle3, _normal),
            new(13, 11, GenData.MenuTitle4, _normal),
            new(8, 14, GenData.MenuGenerate, accent),
            new(8, 15, GenData.MenuContinue, accent),
            new(13, 18, GenData.MenuPrompt, accent)
        ];
        _empty = Block(4, 10, _normal, GenData.NoCharacters);
        _selection = Block(4, 14, accent, GenData.SelectionHelp);
        _loading = [new(11, 8, GenData.Loading[0], _normal), new(13, 10, GenData.Loading[1], _normal)];

        // GEN CS:0ef6, 07e2, 0995, 0a91, 0c2c, 0d50 and 14bb.
        _creationHeading = new(9, 0, GenData.CreationHeading, _normal);
        _replacementHeading = new(9, 0, GenData.ReplacementHeading, _normal);
        _allocation = [new(6, 4, GenData.PointsLeft, accent), .. Block(2, 16, accent, GenData.AllocationHelp)];
        _race = [new(3, 17, GenData.RacePrompt, accent), .. Block(12, 19, accent, GenData.RaceChoices)];
        _sex = [new(3, 17, GenData.SexPrompt, accent), .. Block(12, 19, accent, GenData.SexChoices)];
        _class = [new(3, 17, GenData.ClassPrompt, accent), .. Block(12, 19, accent, GenData.ClassChoices)];
        _namePrompt = new(3, 17, GenData.NamePrompt, accent);
        _savePrompt = new(3, 22, GenData.SavePrompt, accent);
        _replacement = Block(4, 14, accent, GenData.ReplacementHelp);
        _saveError = new(7, 18, GenData.SaveError, error); // CS:136f, colour DS:0daa.
        _returnPrompt = new(14, 19, GenData.ReturnPrompt, error);
    }

    public IEnumerable<ScreenText> Lines(GenSession session)
    {
        switch (session.Screen)
        {
            case GenScreen.MainMenu:
                return _menu;
            case GenScreen.CharacterSelection when !session.HasCharacters && !session.HasSlotProblems:
                return [new(10, 0, _selectionHeading, _normal), .. _empty];
            case GenScreen.CharacterSelection:
                var lines = new List<ScreenText> { new(10, 0, _selectionHeading, _normal) };
                AddRoster(session, lines);
                if (session.HasCharacters)
                {
                    lines.AddRange(_selection);
                }
                else
                {
                    lines.Add(new(4, 14, "No usable saves. Press ESCAPE.", _normal));
                }

                return lines;
            case GenScreen.ReplacementSelection:
            case GenScreen.ReplacementConfirmation:
                var replacement = new List<ScreenText> { _replacementHeading };
                AddRoster(session, replacement);
                if (session.Screen == GenScreen.ReplacementSelection)
                {
                    replacement.AddRange(_replacement);
                }
                else
                {
                    replacement.Add(new(4, 14, $"Replace slot {session.ReplacementSlot}? (Y-N)", _accent));
                }

                return replacement;
            case GenScreen.Creation:
                return CreationLines(session.Creation);
            case GenScreen.SaveError:
                var error = new List<ScreenText> { _saveError, _returnPrompt };
                if (session.SaveProblem is { } problem)
                {
                    problem = problem.ReplaceLineEndings(" ");
                    for (int row = 9, i = 0; row <= 16 && i < problem.Length; row++, i += 34)
                    {
                        error.Add(new(3, row, problem.Substring(i, Math.Min(34, problem.Length - i)), _normal));
                    }
                }
                return error;
            case GenScreen.OutHandoff:
                return _loading;
            default:
                throw new InvalidOperationException("Unrecognized GEN screen.");
        }
    }

    /// <summary>
    /// The "Yes" 0d50 prints at the end of the save prompt once Y is read (DS:0325, teletype in the prompt colour, DS:0dac).
    /// It stays on screen while the character is written.
    /// </summary>
    public ScreenText ConfirmEcho => new(_savePrompt.Column + _savePrompt.Value.Length, _savePrompt.Row, GenData.SaveEcho, _accent);

    /// <summary>
    /// Where the key wait 39c5 draws its cursor on this screen: the BIOS text cursor the prompt left (413c, INT 10h AH=3),
    /// or null where the prompt passed colour 0 (the attribute allocation, 10b8) or the port has a screen of its own.
    /// </summary>
    /// <param name="session">The GEN session.</param>
    /// <returns>The cell and its colour, or null.</returns>
    public GenCursorCell? CursorCell(GenSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        switch (session.Screen)
        {
            case GenScreen.MainMenu:
                return After(_menu[^1], _accent); // 077b: the end of "Thy choice: ", DS:0dac.
            case GenScreen.CharacterSelection when !session.HasCharacters && !session.HasSlotProblems:
                return After(_empty[^1], _normal); // 1792: the end of the last line, DS:0da6.
            case GenScreen.CharacterSelection when session.HasCharacters:
                return After(_selection[^1], _accent); // 1812.
            case GenScreen.ReplacementSelection:
                return After(_replacement[^1], _accent); // 1584.
            case GenScreen.SaveError:
                return After(_returnPrompt, _saveError.Color); // 1396: DS:0daa.
            case GenScreen.Creation:
                var creation = session.Creation;
                return creation.Step switch
                {
                    GenCreationStep.Race => After(_race[0], _accent), // 08ab.
                    GenCreationStep.Sex => After(_sex[0], _accent), // 0a12.
                    GenCreationStep.Class => After(_class[0], _accent), // 0b42.
                    // 0c6e; each typed byte advances the cursor and Backspace moves it back (0cd0).
                    GenCreationStep.Name => new GenCursorCell(
                        _namePrompt.Column + _namePrompt.Value.Length + creation.Name.Length, _namePrompt.Row, _accent),
                    GenCreationStep.Confirmation => After(_savePrompt, _accent), // 0d8c.
                    _ => null
                };
            default:
                return null;
        }
    }

    private static GenCursorCell After(ScreenText line, byte color) =>
        new(line.Column + line.Value.Length, line.Row, color);

    /// <summary>Arrow caps GEN draws around headings (0d18, 14bb, 16dc) and beside the selected attribute (0e07).</summary>
    public IEnumerable<GenCap> Caps(GenSession session)
    {
        switch (session.Screen)
        {
            case GenScreen.CharacterSelection:
                return [new(9, 0, true), new(31, 0, false)];
            case GenScreen.ReplacementSelection:
            case GenScreen.ReplacementConfirmation:
                return [new(8, 0, true), new(32, 0, false)];
            case GenScreen.Creation:
                var creation = session.Creation;
                var caps = new List<GenCap> { new(8, 0, true), new(31, 0, false) };
                if (creation.Step == GenCreationStep.Allocation)
                {
                    int row = 6 + creation.SelectedAttributeIndex;
                    caps.Add(new(11, row, true));
                    caps.Add(new(30, row, false));
                }

                return caps;
            default:
                return [];
        }
    }

    private static ScreenText[] Block(int column, int row, byte color, string[] values) =>
        [.. values.Select((value, i) => new ScreenText(column, row + i, value, color))];

    private void AddRoster(GenSession session, List<ScreenText> lines)
    {
        for (int i = 0; i < session.Slots.Length; i++)
        {
            var slot = session.Slots[i];
            string text = slot.Name ?? slot.Problem ?? "";
            if (text.Length > 20)
            {
                text = text.StartsWith("Cannot read slot ", StringComparison.Ordinal) ? "Cannot read save" : text[..20];
            }

            lines.Add(new(15, 6 + i, $"{(char)('1' + i)}{_separator}{text}", _normal));
        }
    }

    private List<ScreenText> CreationLines(GenCreation creation)
    {
        var lines = new List<ScreenText> { _creationHeading };
        bool allocating = creation.Step == GenCreationStep.Allocation;
        for (int i = 0; i < creation.Attributes.Length; i++)
        {
            lines.Add(new(12, 6 + i, $"{GenData.Attributes[i]}{creation.Attributes[i],2}", _accent));
        }

        if (allocating)
        {
            lines.AddRange(_allocation);
            lines.Add(new(32, 4, $"{creation.PointsRemaining,3}", _accent));
        }
        if (creation.RaceIndex is int race)
        {
            lines.Add(new(14, 13, GenData.RaceLabel + GenData.RaceNames[race], _accent));
        }

        if (creation.SexIndex is int sex)
        {
            lines.Add(new(15, 14, GenData.SexLabel + GenData.SexNames[sex], _accent));
        }

        if (creation.ClassIndex is int characterClass)
        {
            lines.Add(new(13, 15, GenData.ClassLabel + GenData.ClassNames[characterClass], _accent));
        }

        switch (creation.Step)
        {
            case GenCreationStep.Race: lines.AddRange(_race); break;
            case GenCreationStep.Sex: lines.AddRange(_sex); break;
            case GenCreationStep.Class: lines.AddRange(_class); break;
            case GenCreationStep.Name:
                lines.Add(_namePrompt);
                lines.Add(new(19, 17, creation.Name, _accent));
                break;
            case GenCreationStep.Confirmation:
                lines.Add(new(12, 4, creation.Name, _accent));
                lines.Add(_savePrompt);
                break;
        }
        return lines;
    }
}
