using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT Z)tats (bfe6, bee7, be74, bf22, bf3d, be9d) and the Ready menu (b9e2, ba63). Synthetic data only.</summary>
public sealed class OutStatsTests
{
    private const int Hits = 0x16, Coins = 0x24, Experience = 0x26, Vessels = 0xa6, Race = 0x10, Class = 0x12, Sex = 0x14;
    private const int Armours = 0x54, Weapons = 0x60, Gems = 0x4c;

    [Fact]
    public void Ztats_Header_UsesTheDosLinesAndLabels()
    {
        // Arrange. bfe6: " Inventory " title at (13,0), "Player: " and "A Level N" lines at column 2, rows 2 and 3.
        var record = Record();
        Word(record, Experience, 2500);
        Word(record, Sex, 1);
        Word(record, Race, 2);
        Word(record, Class, 3);
        var session = Start(record);

        // Act.
        _ = session.Interact('Z');
        var cells = session.InteractionCells;

        // Assert.
        session.InteractionText.ShouldBe(OutText.ContinuePrompt); // ab39 at the end of bfe6: DS:19d2 under the Ztats line.
        cells.ShouldContain(new OutTextCell(13, 0, "►", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(14, 0, " Inventory ", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(25, 0, "◄", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(2, 2, "Player: " + "QA Walker", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(
            2,
            3,
            "A Level " + "3" + " Female " + "race2 role3",
            OutTextColor.Plain));
    }

    [Fact]
    public void Ztats_Entries_FillTwoThirteenRowColumnsWithDotLeadersAndDottedNumbers()
    {
        // Arrange. bee7: column 2 or 21 from row 5; be74 pads the name with dots to 13; bf22 prints four columns of dots.
        var record = Record();
        Word(record, Hits, 150);
        Word(record, Coins, 1234);
        Word(record, Vessels, 7);
        var session = Start(record);

        // Act.
        _ = session.Interact('Z');
        var entries = session.InteractionCells.Where(cell => cell.Row >= 5).ToArray();

        // Assert.
        entries[0].ShouldBe(new OutTextCell(
            2,
            5,
            OutMessageFixture.AttributeName(0) + new string('.', 13 - OutMessageFixture.AttributeName(0).Length) + ".150",
            OutTextColor.Normal));
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Copper pence.", 4)); // coins % 10
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Silver pieces", 3)); // tens digit
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Gold crowns..", 12)); // coins / 100
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Enemy vessels", 7)); // 0xa6, "Enemy vessels"
    }

    [Fact]
    public void Ztats_MoreThanTwentySixEntries_BreaksPagesAtTwentySixWithTheMoreMarker()
    {
        // Arrange. Seven attributes plus 20 owned weapons would exceed 26: own every weapon, armour and gem.
        var record = Record();
        for (int stat = 0; stat < 7; stat++)
        {
            Word(record, Hits + 2 * stat, 10 + stat);
        }

        for (int index = 1; index < 6; index++)
        {
            Word(record, Armours + 2 * index, 1);
        }

        for (int index = 1; index < 16; index++)
        {
            Word(record, Weapons + 2 * index, 1);
        }

        for (int gem = 0; gem < 4; gem++)
        {
            Word(record, Gems + 2 * gem, 1);
        }

        var session = Start(record);

        // Act.
        _ = session.Interact('Z');
        var first = session.InteractionCells.ToArray();
        string pageBreakPrompt = session.InteractionText;
        _ = session.Interact('x');
        bool stillOpen = session.IsInteracting;
        _ = session.Interact(' ');
        var second = session.InteractionCells.ToArray();
        _ = session.Interact('\r');

        // Assert.
        first.Count(cell => cell.Row >= 5 && cell.Row < 18).ShouldBe(26);
        first.ShouldContain(new OutTextCell(16, 19, "►", OutTextColor.Plain));
        pageBreakPrompt.ShouldBe(OutText.ContinuePrompt); // be9d calls ab39 as well.
        first.ShouldContain(new OutTextCell(17, 19, " More ", OutTextColor.Plain));
        first.Count(cell => cell.Column == 21).ShouldBe(13);
        stillOpen.ShouldBeTrue();
        second.Count(cell => cell.Row >= 5).ShouldBe(31 - 26); // 7 attributes, 5 armour, 15 weapons and 4 gems.
        second.ShouldNotContain(cell => cell.Row == 19);
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe("Ztats");
    }

    [Fact]
    public void Ready_Menu_DrawsTheTitleAndCentresLowercaseLettersOnRowTen()
    {
        // Arrange. b9e2 draws " Ready " at (16,0); ba63 prints letter, DS:2686 and the name at column 15, row 10 - n/2 + k.
        var session = Start(Record());
        _ = session.Interact('R');

        // Act.
        _ = session.Interact('W');
        var cells = session.InteractionCells;

        // Assert.
        cells.ShouldContain(new OutTextCell(17, 0, " Ready ", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(15, 10, "a" + ") " + "Weapon 0", OutTextColor.Normal));
    }

    [Fact]
    public void HidesDungeonLabels_DuringZtatsAndReady_ButNotOtherwise()
    {
        // Arrange. ad9d and ad4d clear the Level and facing labels while the screens are up.
        var session = Start(Record());

        // Act.
        bool before = session.HidesDungeonLabels;
        _ = session.Interact('Z');
        bool ztats = session.HidesDungeonLabels;
        _ = session.Interact(' ');
        bool after = session.HidesDungeonLabels;

        // Assert.
        before.ShouldBeFalse();
        ztats.ShouldBeTrue();
        after.ShouldBeFalse();
    }

    private static OutSession Start(byte[] record) => OutSession.Start(
        new(VideoAdapter.Ega, 2),
        (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
        DungeonDataFixture.Clock);

    private static byte[] Record() => PlayerRecordFixture.Create();

    // The DS:399d to DS:39c7 coin and vessel names are 13 characters, so only the value is dotted.
    private static string Dotted(string name, int value) =>
        name.PadRight(13, '.') + value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4, '.');

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
