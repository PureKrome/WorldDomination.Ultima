using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Gen;

public sealed class GenText
{
    // Steam GEN.EXE's initialized data segment; see docs/exe/GEN.EXE.md.
    private const int HeaderSize = 0x200;
    private const int DataOffset = HeaderSize + 0x4260;
    private readonly string _separator;
    private readonly string _selectionHeading;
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
    private readonly string[] _attributes;
    private readonly string _raceLabel;
    private readonly string _sexLabel;
    private readonly string _classLabel;
    private readonly string[] _sexNames;
    private readonly string[] _raceNames;
    private readonly string[] _classNames;
    private readonly byte _normal;
    private readonly byte _accent;

    public GenText(ReadOnlySpan<byte> executable, VideoAdapter adapter)
    {
        if (executable.Length <= DataOffset || !executable.StartsWith("MZ"u8) ||
            BinaryPrimitives.ReadUInt16LittleEndian(executable[8..]) * 16 != HeaderSize)
        {
            throw new InvalidDataException("Unrecognized GEN.EXE MZ or data segment layout.");
        }

        var data = executable[DataOffset..];
        _normal = adapter == VideoAdapter.Cga ? (byte)3 : (byte)15;
        byte accent = _accent = adapter == VideoAdapter.Cga ? _normal : (byte)11;
        byte error = adapter == VideoAdapter.Cga ? (byte)1 : (byte)12;
        _separator = ReadString(data, 0x48f, 2);
        _selectionHeading = ReadString(data, 0x59b, 22);
        _menu =
        [
            new(12, 6, ReadString(data, 0x1b2, 28), _normal),
            new(14, 9, ReadString(data, 0x1c3, 26), _normal),
            new(14, 10, ReadString(data, 0x1d0, 26), _normal),
            new(13, 11, ReadString(data, 0x1dd, 27), _normal),
            new(8, 14, ReadString(data, 0x1ec, 32), accent),
            new(8, 15, ReadString(data, 0x206, 32), accent),
            new(13, 18, ReadString(data, 0x220, 27) + "_", accent)
        ];
        _empty =
        [
            new(4, 10, ReadString(data, 0x5b1, 36), _normal),
            new(4, 11, ReadString(data, 0x5d2, 36), _normal),
            new(4, 12, ReadString(data, 0x5f4, 36), _normal),
            new(4, 13, ReadString(data, 0x616, 36), _normal)
        ];
        _selection =
        [
            new(4, 14, ReadString(data, 0x634, 36), accent),
            new(4, 15, ReadString(data, 0x656, 36), accent),
            new(4, 16, ReadString(data, 0x678, 36), accent)
        ];
        _loading =
        [
            new(11, 8, ReadString(data, 0x579, 29), _normal),
            new(13, 10, ReadString(data, 0x58c, 27), _normal)
        ];

        // GEN CS:0ef6, 07e2, 0995, 0a91, 0c2c, 0d50 and 14bb.
        _creationHeading = new(9, 0, ReadString(data, 0x2f2, 23), _normal);
        _replacementHeading = new(9, 0, ReadString(data, 0x492, 23), _normal);
        _allocation =
        [
            new(6, 4, ReadString(data, 0x32b, 26), accent),
            .. ReadLines(data, 2, 16, accent, [0x3b8, 0x3dd, 0x3fe, 0x421, 0x444])
        ];
        _attributes = ReadLines(data, 12, 6, accent, [0x346, 0x359, 0x36c, 0x37f, 0x392, 0x3a5], minimumLength: 2)
            .Select(line => line.Value[..^2]).ToArray();
        _race = [new(3, 17, ReadString(data, 0x22d, 17), accent),
            .. ReadLines(data, 12, 19, accent, [0x23f, 0x248, 0x24f, 0x258], minimumLength: 3)];
        _sex = [new(3, 17, ReadString(data, 0x269, 16), accent),
            .. ReadLines(data, 12, 19, accent, [0x27a, 0x282])];
        _class = [new(3, 17, ReadString(data, 0x29e, 18), accent),
            .. ReadLines(data, 12, 19, accent, [0x2b1, 0x2bc, 0x2c6, 0x2d0], minimumLength: 3)];
        _namePrompt = new(3, 17, ReadString(data, 0x2e1, 16), accent);
        _savePrompt = new(3, 22, ReadString(data, 0x309, 27), accent);
        _raceLabel = ReadString(data, 0x262, 6);
        _sexLabel = ReadString(data, 0x28c, 5);
        _sexNames = [ReadString(data, 0x292, 4), ReadString(data, 0x297, 6)];
        _raceNames = ReadPointerTable(data, 0x13c); // DS:013c race name pointers (07e2).
        _classNames = ReadPointerTable(data, 0x160); // DS:0160 class name pointers (0a91).
        _classLabel = ReadString(data, 0x2d9, 7);
        _replacement = ReadLines(data, 4, 14, accent, [0x4aa, 0x4c8, 0x4e8, 0x503, 0x521]);
        _saveError = new(7, 18, ReadString(data, 0x463, 27), error); // CS:136f, colour DS:0daa.
        _returnPrompt = new(14, 19, ReadString(data, 0x47f, 12), error);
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
            lines.Add(new(12, 6 + i, $"{_attributes[i]}{creation.Attributes[i],2}", _accent));
        }

        if (allocating)
        {
            lines.AddRange(_allocation);
            lines.Add(new(32, 4, $"{creation.PointsRemaining,3}", _accent));
        }
        if (creation.RaceIndex is int race)
        {
            lines.Add(new(14, 13, _raceLabel + _raceNames[race], _accent));
        }

        if (creation.SexIndex is int sex)
        {
            lines.Add(new(15, 14, _sexLabel + _sexNames[sex], _accent));
        }

        if (creation.ClassIndex is int characterClass)
        {
            lines.Add(new(13, 15, _classLabel + _classNames[characterClass], _accent));
        }

        switch (creation.Step)
        {
            case GenCreationStep.Race: lines.AddRange(_race); break;
            case GenCreationStep.Sex: lines.AddRange(_sex); break;
            case GenCreationStep.Class: lines.AddRange(_class); break;
            case GenCreationStep.Name:
                lines.Add(_namePrompt);
                lines.Add(new(19, 17, creation.Name + "_", _accent));
                break;
            case GenCreationStep.Confirmation:
                lines.Add(new(12, 4, creation.Name, _accent));
                lines.Add(_savePrompt);
                break;
        }
        return lines;
    }

    private static ScreenText[] ReadLines(
        ReadOnlySpan<byte> data,
        int column,
        int row,
        byte color,
        int[] offsets,
        int minimumLength = 0)
    {
        var lines = new ScreenText[offsets.Length];
        for (int i = 0; i < offsets.Length; i++)
        {
            lines[i] = new(column, row + i, ReadString(data, offsets[i], 38, minimumLength), color);
        }

        return lines;
    }

    private static string[] ReadPointerTable(ReadOnlySpan<byte> data, int table)
    {
        var names = new string[4];
        for (int i = 0; i < names.Length; i++)
        {
            int entry = table + (i * 2);
            if (entry + 2 > data.Length)
            {
                throw new InvalidDataException($"Unrecognized GEN.EXE text at DS:{table:x4}.");
            }

            names[i] = ReadString(data, BinaryPrimitives.ReadUInt16LittleEndian(data[entry..]), 12, 1);
        }

        return names;
    }

    private static string ReadString(ReadOnlySpan<byte> data, int offset, int maxLength, int minimumLength = 0)
    {
        if (offset < data.Length)
        {
            var bytes = data[offset..];
            int length = bytes[..Math.Min(bytes.Length, maxLength + 1)].IndexOf((byte)0);
            if (length >= minimumLength)
            {
                return Encoding.ASCII.GetString(bytes[..length]);
            }
        }
        throw new InvalidDataException($"Unrecognized GEN.EXE text at DS:{offset:x4}.");
    }
}
