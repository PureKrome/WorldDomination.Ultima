using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT names, articles and coin lines (0761, b900, 3c31, 873d). Synthetic data only.</summary>
public sealed class OutMessageTests
{
    private const int Data = 0xd680, WeaponTable = 0x277e, SpareText = 0x3600;

    [Theory]
    [InlineData(4, new[] { OutText.ThouDostFind + "4" + OutText.Copper })]
    [InlineData(34, new[] { OutText.ThouDostFind + "4" + OutText.Copper, " 3" + OutText.Silver })]
    [InlineData(1234, new[] { OutText.ThouDostFind + "4" + OutText.Copper, " 3" + OutText.Silver + " 1" + OutText.Gold })]
    [InlineData(3000, new[] { OutText.ThouDostFind + " 3" + OutText.Gold })]
    [InlineData(100, new[] { OutText.ThouDostFind })]
    public void Coins_PairsCopperSilverAndGoldTwoToALine(int coins, string[] expected)
    {
        // Arrange. 0761 prints the units, the tens digit and the thousands; the hundreds are not shown.
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(OutText.ThouDostFind); // The caller's inline prefix (0953, 1351).

        // Act.
        writer.Coins(coins, 0);

        // Assert.
        lines.ShouldBe(expected);
        writer.Open.Text.ShouldBeEmpty();
    }

    [Fact]
    public void Coins_GainCappedToZero_PrintsNothingAndLeavesThePrefixOpen()
    {
        // Arrange. 0761 prints everything, the DS:018f/018d terminator included, inside if (param_1 != 0).
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(OutText.KilledThe + "QA imp");

        // Act.
        writer.Coins(0, 6);
        writer.ResetCursor(); // bd65 follows and ends with 9fd6(1,0x18).

        // Assert.
        lines.ShouldBeEmpty();
        writer.Open.ShouldBe(new OutOpenRow(OutText.KilledThe + "QA imp", 0));
    }

    [Fact]
    public void Print_AfterTheCursorReset_OverwritesTheOpenRowAndKeepsItsTail()
    {
        // Arrange. a043 draws characters at the cursor without clearing the rest of row 24.
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print("Killed the QA imp");
        writer.ResetCursor();

        // Act.
        writer.Line("Wolf");

        // Assert.
        lines.ShouldBe(["Wolfed the QA imp"]);
        writer.Open.ShouldBe(new OutOpenRow("", 0));
    }

    [Theory]
    [InlineData(true, "Chest")]
    [InlineData(false, OutText.Mimic)]
    public void PrintedName_TypeEleven_UsesMimicOnlyWhereDosPrintsTheName(bool tableName, string expected)
    {
        // Arrange. 3c31 prints DS:085d for type 11; the 3ba5 sprite label uses the table name.
        byte[] exe = DungeonDataFixture.Create();
        Encoding.ASCII.GetBytes("Chest\0").CopyTo(exe.AsSpan(Data + SpareText));
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan(Data + 0x3930 + 2 * 11), SpareText);
        var data = DungeonData.Read(exe).ShouldNotBeNull();

        // Act.
        string name = tableName ? data.MonsterName(11) : data.PrintedName(11);

        // Assert.
        name.ShouldBe(expected);
    }

    [Fact]
    public void Act_AdjacentMonster_PrintsAttackedByAndHitLines()
    {
        // Arrange. 873d: "Attacked by ", the name and DS:018d, then "Hit! " (DS:01ac), the damage and DS:01d8.
        var random = new DungeonRandom(0);
        var run = CreateRun(DungeonDataFixture.Create(), random);
        var record = RecordWithStats();
        run.Grid.SetMonster((1, 2), 2);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        run.Act(record, messages);

        // Assert.
        messages[0].ShouldBe(OutText.AttackedBy + "Monster" + OutText.Exclaim);
        messages[^1].ShouldStartWith(OutText.HitPrefix);
        messages[^1].ShouldEndWith(OutText.DamageSuffix);
    }

    [Theory]
    [InlineData("Axe", new[] { OutText.ThiefStole + OutText.ArticleN + "Axe" })]
    [InlineData("Dagger", new[] { OutText.ThiefStole + " Dagger" })]
    [InlineData("Great Sword Plus", new[] { OutText.ThiefStole + " ", "Great Sword Plus" })]
    public void Act_Thief_NamesTheStolenWeaponWithItsArticle(string weapon, string[] expected)
    {
        // Arrange. 873d: "Thief stole a", "n " before a vowel (b900) or a space, the DS:277e name; names over 11
        // characters go on their own line.
        byte[] exe = DungeonDataFixture.Create();
        Encoding.ASCII.GetBytes(weapon + "\0").CopyTo(exe.AsSpan(Data + SpareText));
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan(Data + WeaponTable + 2 * 3), SpareText);
        var random = new DungeonRandom(0);
        var run = CreateRun(exe, random);
        var record = RecordWithStats();
        record.Inventory.ChangeOwned(OutItemKind.Weapon, 3, 1);
        run.Grid.SetMonster((1, 2), 2);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        run.Act(record, messages);

        // Assert.
        messages.Skip(1).Take(expected.Length).ShouldBe(expected);
        record.Inventory.Owned(OutItemKind.Weapon, 3).ShouldBe(0);
    }

    private static DungeonRun CreateRun(byte[] exe, DungeonRandom random) => new(
        DungeonData.Read(exe).ShouldNotBeNull(),
        (0, 1),
        PlayerRecordFixture.Seed,
        DungeonDataFixture.Clock,
        random);

    private static OutRecord RecordWithStats()
    {
        var bytes = PlayerRecordFixture.Create();
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x12), 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x18), 30);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x1a), 50);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x22), 30);
        return new OutRecord(new Domain.Saves.PlayerRecord(bytes), "synthetic");
    }
}
