using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE 662f: the Ztats screen. A header, then up to 26 entries per page in two 13-row columns; each entry is its
// name, dots out to 13 columns, and the number right-aligned in four columns with dot leaders. The inventory view
// and its index ranges are the same as OUT's (OutInventory); the layout is not OUT's paraphrased page model.
internal sealed class SpaceStats
{
    internal const int PromptColumn = 1, PromptRow = 24;
    private const int PageSize = 26, Rows = 13, NameWidth = 13, ValueWidth = 4;
    private const int LeftColumn = 2, RightColumn = 19, FirstRow = 5;
    private const int HitPointsOffset = 0x16, CoinsOffset = 0x24, ExperienceOffset = 0x26, KillsOffset = 0xa6;
    private const int RaceOffset = 0x10, ClassOffset = 0x12, SexOffset = 0x14, FirstStatOffset = 0x16, StatCount = 7;
    private const int StatNames = 0x1514, RaceNames = 0x14a6, ClassNames = 0x14ca;
    private readonly List<SpaceTextCell> _header = [];
    private readonly List<SpaceTextCell> _entries = [];
    private readonly SpaceAssets _assets;
    private int _page;

    internal SpaceStats(byte[] record, SpaceAssets assets)
    {
        _assets = assets;
        BuildHeader(record, assets);
        BuildEntries(record, assets);
        Cells = Page();
    }

    /// <summary>The text on screen now: the header, this page's entries and, if more follow, the More marker.</summary>
    internal IReadOnlyList<SpaceTextCell> Cells { get; private set; }

    /// <summary>The frame-title caps now on screen: around the Inventory title and, if more follow, around the More text.</summary>
    internal IReadOnlyList<SpaceGlyphCell> Glyphs =>
        HasNextPage ? [new(13, 0, true), new(25, 0, false), new(16, 19, true), new(23, 19, false)] : [new(13, 0, true), new(25, 0, false)];

    /// <summary>Whether a page break (64e6) follows: more than 26 entries remain.</summary>
    internal bool HasNextPage => (_page + 1) * PageSize < _entries.Count;

    // 64e6, then 6586 restarts its index: the entry area is cleared and the next 26 entries are laid out.
    internal void NextPage()
    {
        _page++;
        Cells = Page();
    }

    private List<SpaceTextCell> Page()
    {
        var cells = new List<SpaceTextCell>(_header);
        var page = _entries.Skip(_page * PageSize).Take(PageSize).ToList();
        for (int i = 0; i < page.Count; i++)
        {
            // 6530: indices above 12 start the second column.
            cells.Add(page[i] with { Column = i > Rows - 1 ? RightColumn : LeftColumn, Row = i % Rows + FirstRow });
        }

        if (HasNextPage)
        {
            // 64e6: the " More " text at row 19, between the glyphs from 5662 and 5704 (see Glyphs).
            cells.Add(new(17, 19, _assets.Text(SpaceTexts.More), SpaceTextColor.Normal));
        }

        return cells;
    }

    private void BuildHeader(byte[] record, SpaceAssets assets)
    {
        // 5662 and 5704 draw the arrow glyphs around the Inventory title (see Glyphs).
        _header.Add(new(14, 0, assets.Text(SpaceTexts.Inventory), SpaceTextColor.Normal));
        int end = record.AsSpan().IndexOf((byte)0);
        _header.Add(new(2, 2, assets.Text(SpaceTexts.Player) + Encoding.ASCII.GetString(record, 0, end < 0 ? record.Length : end), SpaceTextColor.Plain));

        // 6237: level is experience / 1000 + 1 as a signed word.
        int level = Word(record, ExperienceOffset) / 1000 + 1;
        string sex = assets.Text(Word(record, SexOffset) == 0 ? SpaceTexts.Male : SpaceTexts.Female);
        string race = Known(Word(record, RaceOffset)) ? assets.Name(RaceNames, Word(record, RaceOffset)) : string.Empty;
        string role = Known(Word(record, ClassOffset)) ? assets.Name(ClassNames, Word(record, ClassOffset)) : string.Empty;
        _header.Add(new(2, 3, $"{assets.Text(SpaceTexts.Level)}{level.ToString(CultureInfo.InvariantCulture)}{sex}{race} {role}", SpaceTextColor.Plain));
    }

    private static bool Known(int index) => index is >= 0 and < 4;

    private void BuildEntries(byte[] record, SpaceAssets assets)
    {
        for (int i = 0; i < StatCount; i++)
        {
            Entry(assets.Name(StatNames, i), Word(record, FirstStatOffset + i * sizeof(short)), SpaceTextColor.Normal);
        }

        // The coin lines come from the decimal digits of the coin count; none of them is a page-break point.
        int coins = Word(record, CoinsOffset);
        if (coins % 10 != 0)
        {
            Entry(assets.Text(SpaceTexts.Copper), coins % 10, SpaceTextColor.Normal);
        }

        if (coins % 100 > 9)
        {
            Entry(assets.Text(SpaceTexts.Silver), coins % 100 / 10, SpaceTextColor.Normal);
        }

        if (coins > 99)
        {
            Entry(assets.Text(SpaceTexts.Gold), coins / 100, SpaceTextColor.Normal);
        }

        if (Word(record, KillsOffset) != 0)
        {
            Entry(assets.Text(SpaceTexts.Vessels), Word(record, KillsOffset), SpaceTextColor.Normal);
        }

        var inventory = new OutInventory(record);
        Inventory(inventory, OutItemKind.Armour, 0x15d2, assets);
        Inventory(inventory, OutItemKind.Weapon, 0x13e8, assets);
        Inventory(inventory, OutItemKind.Spell, 0x157a, assets);
        Inventory(inventory, OutItemKind.Vehicle, 0x1618, assets);
        Inventory(inventory, OutItemKind.Gem, 0x164e, assets);
    }

    // 6586: owned entries from index 1 (gems from 0), the readied one in red.
    private void Inventory(OutInventory inventory, OutItemKind kind, int names, SpaceAssets assets)
    {
        int readied = kind == OutItemKind.Gem ? -1 : inventory.Readied(kind);
        for (int index = kind == OutItemKind.Gem ? 0 : 1; index < OutInventory.Count(kind); index++)
        {
            int owned = inventory.Owned(kind, index);
            if (owned != 0)
            {
                Entry(assets.Name(names, index), owned, index == readied ? SpaceTextColor.Highlight : SpaceTextColor.Normal);
            }
        }
    }

    // 656b: 5915 prints the unsigned word in four columns with '.' for the leading blanks; 64bd pads the name with dots.
    private void Entry(string name, int value, SpaceTextColor color)
    {
        if (value == 0)
        {
            return;
        }

        string number = unchecked((ushort)value).ToString(CultureInfo.InvariantCulture).PadLeft(ValueWidth, '.');
        _entries.Add(new(0, 0, name + new string('.', Math.Max(0, NameWidth - name.Length)) + number, color));
    }

    private static int Word(byte[] record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(offset));
}
