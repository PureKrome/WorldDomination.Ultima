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

    [Fact]
    public void Run_IndexesOutsideTheirTables_PrintNothing()
    {
        // Arrange: the original would print EXE bytes (bugs row 11).
        var character = Character(record =>
        {
            record[0x11] = 4;
            record[0x12] = 0xff;
            record[0x2b] = 10;
            record[0x2c] = 7;
            record[0x2d] = 10;
        });

        // Act.
        var blocks = ZtatusCommand.Run(character);

        // Assert.
        blocks[0].Text.ShouldBe("ABC\nA LEVEL 00 FEMALE  \n\n  WEAPON-");
        blocks[2].Text.ShouldBe("  ARMOUR-");
        blocks[4].Text.ShouldBe("SPELL-");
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
