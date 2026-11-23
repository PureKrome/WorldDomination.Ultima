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
    [InlineData(4, new[] { "#1c74#192" })]
    [InlineData(34, new[] { "#1c74#192", " 3#19c" })]
    [InlineData(1234, new[] { "#1c74#192", " 3#19c 1#1a5" })]
    [InlineData(3000, new[] { "#1c7 3#1a5" })]
    [InlineData(100, new[] { "#1c7" })]
    public void CoinLines_PairsCopperSilverAndGoldTwoToALine(int coins, string[] expected)
    {
        // Arrange. 0761 prints the units, the tens digit and the thousands; the hundreds are not shown.
        var executable = OutExecutable.Read(DungeonDataFixture.Create()).ShouldNotBeNull();

        // Act.
        var lines = OutText.CoinLines(executable, OutMessageFixture.Text(0x1c7), coins);

        // Assert.
        lines.ShouldBe(expected);
    }

    [Theory]
    [InlineData(true, "Chest")]
    [InlineData(false, "#85d")]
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
        messages[0].ShouldBe("#16f0Monster#18d");
        messages[^1].ShouldStartWith("#1ac");
        messages[^1].ShouldEndWith("#1d8");
    }

    [Theory]
    [InlineData("Axe", new[] { "#1738#1746Axe" })]
    [InlineData("Dagger", new[] { "#1738 Dagger" })]
    [InlineData("Great Sword Plus", new[] { "#1738 ", "Great Sword Plus" })]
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
