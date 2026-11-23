using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>One screen of Z)tats: everything drawn at once, and whether the " More " title is showing.</summary>
public sealed record MondainStatsPage(IReadOnlyList<MondainTextRun> Runs, bool More, IReadOnlyList<MondainCap> Caps);

/// <summary>The inventory screen 478e builds from the player record, paged by 46e5 after 26 entries.</summary>
public sealed class MondainStats
{
    private const int PageEntries = 26, Rows = 13, NameWidth = 13, NumberWidth = 4;
    private readonly List<MondainStatsPage> _pages = [];

    private MondainStats()
    {
    }

    /// <summary>The screens in the order DOS shows them, each ended by 3ae2's Space-or-Enter wait.</summary>
    public IReadOnlyList<MondainStatsPage> Pages => _pages;

    /// <summary>Printed at (1, 24) while each screen waits (3ae2).</summary>
    public string Prompt { get; private set; } = string.Empty;

    /// <summary>Builds the screens from the 820-byte record at the moment Z is pressed.</summary>
    internal static MondainStats Build(byte[] record)
    {
        var stats = new MondainStats();
        stats.Prompt = MondainArena.ContinuePrompt;
        stats.Fill(record);
        return stats;
    }

    // 40e9: experience / 1000 + 1.
    private static int Level(ReadOnlySpan<byte> record) => Word(record, 0x26) / 1000 + 1;

    private static short Word(ReadOnlySpan<byte> record, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(record[offset..]);

    // 390f: an unsigned word.
    private static string Number(int value) => ((ushort)value).ToString(CultureInfo.InvariantCulture);

    private static string Name(ReadOnlySpan<byte> record)
    {
        var text = record[..0x10];
        int length = text.IndexOf((byte)0);
        return Encoding.ASCII.GetString(length < 0 ? text : text[..length]);
    }

    // 468f: two columns of 13 rows starting at row 5.
    private static (int Column, int Row) Cell(int counter) => (counter > 12 ? 21 : 2, counter % Rows + 5);

    private void Fill(byte[] record)
    {
        var header = new List<MondainTextRun>
        {
            new(14, 0, MondainText.InventoryTitle),
            new(2, 2, MondainText.PlayerLabel + Name(record), Ink: MondainInk.Bright),
            new(
                2,
                3,
                MondainText.LevelLabel + Number(Level(record)) + (Word(record, 0x14) == 0 ? MondainText.MaleWord : MondainText.FemaleWord)
                + (MondainText.Lookup(MondainText.RaceNames, Word(record, 0x10)) ?? string.Empty) + " "
                + (MondainText.Lookup(MondainText.ClassNames, Word(record, 0x12)) ?? string.Empty),
                Ink: MondainInk.Bright)
        };
        var page = new List<MondainTextRun>(header);
        int counter = 0;

        void Add(string text, MondainInk ink)
        {
            var (column, row) = Cell(counter++);
            page.Add(new(column, row, text, Ink: ink));
        }

        // 46e5: every nonzero entry of a table; the readied one is highlighted; page break after 26.
        void Table(int stock, string[] names, int from, int to, int readied)
        {
            for (int index = from; index <= to; index++)
            {
                int owned = Word(record, stock + index * sizeof(short));
                if (owned == 0)
                {
                    continue;
                }

                if (counter > PageEntries - 1)
                {
                    page.Add(new(17, 19, MondainText.MoreTitle));
                    _pages.Add(new(page, true, [new(13, 0, true), new(25, 0, false), new(16, 19, true), new(23, 19, false)]));
                    page = [.. header];
                    counter = 0;
                }

                string name = MondainText.Lookup(names, index) ?? string.Empty;
                Add(
                    name + new string('.', Math.Max(0, NameWidth - name.Length)) + Number(owned).PadLeft(NumberWidth, '.'),
                    index == readied ? MondainInk.Highlight : MondainInk.Text);
            }
        }

        // Statistics 0x16-0x22, then the coin counts, then the vessels destroyed.
        Table(0x16, MondainText.StatNames, 0, 6, -1);
        int coins = Word(record, 0x24);
        if (coins % 10 != 0)
        {
            Add(MondainText.CopperLabel + Number(coins % 10).PadLeft(NumberWidth, '.'), MondainInk.Text);
        }

        if (coins % 100 > 9)
        {
            Add(MondainText.SilverLabel + Number(coins % 100 / 10).PadLeft(NumberWidth, '.'), MondainInk.Text);
        }

        if (coins > 99)
        {
            Add(MondainText.GoldLabel + Number(coins / 100).PadLeft(NumberWidth, '.'), MondainInk.Text);
        }

        if (Word(record, 0xa6) != 0)
        {
            Add(MondainText.VesselsLabel + Number(Word(record, 0xa6)).PadLeft(NumberWidth, '.'), MondainInk.Text);
        }

        Table(0x54, MondainText.ArmourNames, 1, 5, Word(record, 0x2e));
        Table(0x60, MondainText.WeaponNames, 1, 15, Word(record, 0x2a));
        Table(0x80, MondainText.SpellNames, 1, 10, Word(record, 0x2c));
        Table(0x96, MondainText.VesselNames, 1, 7, Word(record, 0x30));
        Table(0x4c, MondainText.GemNames, 0, 3, -1);
        _pages.Add(new(page, false, [new(13, 0, true), new(25, 0, false)]));
    }
}
