using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class ZtatusTests
{
    [Fact]
    public void Run_NewCharacter_LaysOutTheLabelsWhereTheOriginalPutsThem()
    {
        // Arrange: a level 0 male human wizard with bare hands.
        var character = Character(record =>
        {
            record[0x10] = (byte)'M';
            record[0x11] = 2;
            record[0x15] = 0x25;
            record[0x16] = 0x20;
            record[0x17] = 0x21;
            record[0x18] = 0x10;
            record[0x19] = 0x11;
            record[0x1a] = 0x26;
        });

        // Act.
        var blocks = ZtatusCommand.Run(character);

        // Assert.
        blocks.ShouldBe(
        [
            new ZtatusBlock(1, 0, "ABC\nA LEVEL 00 MALE HUMAN WIZARD\n\n  WEAPON-HANDS"),
            new ZtatusBlock(29, 3, "TORCHES-00"),
            new ZtatusBlock(1, 4, "  ARMOUR-SKIN"),
            new ZtatusBlock(32, 4, "KEYS-00"),
            new ZtatusBlock(4, 5, "SPELL-NONE"),
            new ZtatusBlock(31, 5, "TOOLS-00"),
            new ZtatusBlock(1, 6, "STRENGTH-25"),
            new ZtatusBlock(2, 7, "AGILITY-20"),
            new ZtatusBlock(16, 6, "STAMINA-21"),
            new ZtatusBlock(15, 7, "CHARISMA-10"),
            new ZtatusBlock(30, 6, "WISDOM-11"),
            new ZtatusBlock(29, 7, "INTELL.-26"),
            new ZtatusBlock(1, 9, "WEAPONS: "),
            new ZtatusBlock(1, 12, "ARMOUR: "),
            new ZtatusBlock(1, 14, "SPELLS: "),
            new ZtatusBlock(1, 18, "ITEMS: "),
        ]);
    }

    [Fact]
    public void Run_CarriedThings_ListsEveryNonZeroCountWithItsName()
    {
        // Arrange: an axe and a quick sword, chain, the first and last spells, the ring, the boots and tri-lithium.
        var character = Character(record =>
        {
            record[0x10] = (byte)'F';
            record[0x11] = 3;
            record[0x12] = 3;
            record[0x20] = 0x12;
            record[0x2b] = 9;
            record[0x2c] = 6;
            record[0x2d] = 9;
            record[0x43] = 0x01;
            record[0x49] = 0x02;
            record[0x63] = 0x01;
            record[0x81] = 0x03;
            record[0x89] = 0x04;
            record[0xa0] = 0x01;
            record[0xa3] = 0x02;
            record[0xaf] = 0x99;
        });

        // Act.
        var blocks = ZtatusCommand.Run(character);

        // Assert: BOOTS takes no S.
        blocks[0].Text.ShouldBe("ABC\nA LEVEL 12 FEMALE HOBBIT THIEF\n\n  WEAPON-QUICK SWORD");
        blocks[2].Text.ShouldBe("  ARMOUR-POWER");
        blocks[4].Text.ShouldBe("SPELL-KILL");
        blocks[12].Text.ShouldBe("WEAPONS: AXES-01 QUICK SWORDS-02 ");
        blocks[13].Text.ShouldBe("ARMOUR: CHAIN-01 ");
        blocks[14].Text.ShouldBe("SPELLS: LIGHTS-03 KILLS-04 ");
        blocks[15].Text.ShouldBe("ITEMS: RINGS-01 BOOTS-02 TRI-LITHIUMS-99 ");
    }

    // 508c prints by an 8-bit sum: the record byte plus 0x44 for the race. One wrong key at TYPE takes 0x31 off the race byte (bugs row 8), six take 0x126 off.
    [Theory]
    [InlineData(0xcf, "HANDS")]
    [InlineData(0xd0, "DAGGER")]
    [InlineData(0xd1, "MACE")]
    [InlineData(0xd2, "AXE")]
    [InlineData(0xda, "CLOTH")]
    [InlineData(0xbd, "IN THE WATER.")]
    [InlineData(0x07, "THIEF")]
    [InlineData(0x08, "")]
    [InlineData(0xbc, "")]
    [InlineData(0x9e, "")]
    public void Run_ARaceByteOutsideTheRaces_PrintsTheNameTheSumNames(int race, string name)
    {
        // Arrange.
        var character = Character(record => record[0x12] = (byte)race);

        // Act.
        var blocks = ZtatusCommand.Run(character);

        // Assert: a sum outside 01-4b prints nothing.
        blocks[0].Text.ShouldStartWith($"ABC\nA LEVEL 00 FEMALE {name} FIGHTER\n");
    }

    [Fact]
    public void Run_OtherBytesOutsideTheirRanges_PrintTheNamesTheSumsName()
    {
        // Arrange: class 4 + 0x48 = 4c, weapon 10 + 0x13 = 1d, armour 7 + 0x1d = 24, spell 10 + 0x24 = 2e.
        var character = Character(record =>
        {
            record[0x11] = 4;
            record[0x2b] = 10;
            record[0x2c] = 7;
            record[0x2d] = 10;
        });

        // Act.
        var blocks = ZtatusCommand.Run(character);

        // Assert.
        blocks[0].Text.ShouldBe("ABC\nA LEVEL 00 FEMALE HUMAN \n\n  WEAPON-SKIN");
        blocks[2].Text.ShouldBe("  ARMOUR-NONE");
        blocks[4].Text.ShouldBe("SPELL-RING");
    }

    private static PlayerRecord Character(Action<byte[]> edit)
    {
        var record = new byte[PlayerRecord.RecordSize];
        "ABC"u8.CopyTo(record);
        edit(record);
        PlayerRecord.TryRead(record, out var character);
        return character!;
    }
}
