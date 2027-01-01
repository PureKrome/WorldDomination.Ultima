using static WorldDomination.Ultima.Two.DomainTests.Commands.OfferCommandTests.OfferFixture;
using static WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests.DungeonLetterCommandsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.OfferCommandTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class AnswerTests
{
    [Fact]
    public void Answer_GivenOtherKeysAndADigit_ShouldIgnoreTheKeysAndEchoTheDigit()
    {
        // Arrange.
        var fixture = Town(0x05);
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom());
        command.TakeText();

        // Act.
        command.Answer((byte)'A');
        string ignored = command.TakeText();
        command.Answer((byte)'3');

        // Assert.
        ignored.ShouldBeEmpty();
        command.TakeText().ShouldBe("3\nTHANK YOU VERY MUCH!");
        command.Prompting.ShouldBe(OfferPrompt.None);
    }

    [Fact]
    public void Answer_GivenAPlainPerson_ShouldTakeTheGoldAndThank()
    {
        // Arrange: no bit 7, so no gift; 0999 minus 5 hundred is 0499.
        var fixture = Town(0x05);

        // Act.
        string text = Offer(fixture, '5');

        // Assert.
        text.ShouldBe("5\nTHANK YOU VERY MUCH!");
        fixture.Gold.ShouldBe(((byte)0x04, (byte)0x99));
    }

    [Fact]
    public void Answer_GivenNotEnoughGold_ShouldBeepAndKeepTheGold()
    {
        // Arrange.
        var fixture = Town(0x81);
        fixture.SetGold(0x02, 0x00);
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom());

        // Act.
        command.Answer((byte)'5');

        // Assert.
        command.TakeText().ShouldEndWith("5\nYOU DONT HAVE THAT MUCH!");
        command.End.ShouldBe(CommandEnd.Beeped);
        fixture.Gold.ShouldBe(((byte)0x02, (byte)0x00));
    }

    [Fact]
    public void Answer_GivenZeroGold_ShouldStillAnswer()
    {
        // Arrange.
        var fixture = Town(0x05);

        // Act.
        string text = Offer(fixture, '0');

        // Assert.
        text.ShouldBe("0\nTHANK YOU VERY MUCH!");
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x99));
    }

    [Theory]
    [InlineData('5', "ENILNO IS YOURS!", 1)]
    [InlineData('9', "ENILNO IS YOURS!", 1)]
    [InlineData('4', "THANK YOU VERY MUCH!", 0)]
    public void Answer_GivenObject81_ShouldGiveTheQuickSwordForFiveHundredOrMore(char digit, string reply, int sword)
    {
        // Arrange.
        var fixture = Town(0x81);

        // Act.
        string text = Offer(fixture, digit);

        // Assert.
        text.ShouldEndWith(reply);
        fixture.Record[0x40 + 9].ShouldBe((byte)sword);
    }

    [Fact]
    public void Answer_GivenObject82WithoutTheQuest_ShouldSayEarnTheRing()
    {
        // Arrange.
        var fixture = Town(0x82);

        // Act.
        string text = Offer(fixture, '5');

        // Assert.
        text.ShouldEndWith("EARN THE RING!");
        fixture.Record[0xa0].ShouldBe((byte)0);
        fixture.Gold.ShouldBe(((byte)0x04, (byte)0x99));
    }

    [Fact]
    public void Answer_GivenObject82WithTheQuest_ShouldGiveTheRing()
    {
        // Arrange.
        var fixture = Town(0x82);
        fixture.Record[0x36] = 1;

        // Act.
        string text = Offer(fixture, '7');

        // Assert.
        text.ShouldEndWith("THE RING IS YOURS!");
        fixture.Record[0xa0].ShouldBe((byte)1);
    }

    [Fact]
    public void Answer_GivenObject82WithALittleGold_ShouldOnlyThank()
    {
        // Arrange.
        var fixture = Town(0x82);
        fixture.Record[0x36] = 1;

        // Act.
        string text = Offer(fixture, '4');

        // Assert.
        text.ShouldEndWith("THANK YOU VERY MUCH!");
        fixture.Record[0xa0].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData('0')]
    [InlineData('9')]
    public void Answer_GivenObject83_ShouldGiveAWeaponWhateverTheGold(char digit)
    {
        // Arrange: the roll 0x0a (and 7 is 2) picks weapon 3.
        var fixture = Town(0x83);

        // Act.
        string text = Offer(fixture, digit, 0x0a);

        // Assert.
        text.ShouldEndWith("HERE TAKE THIS!");
        fixture.Record[0x40 + 3].ShouldBe((byte)1);
    }

    [Fact]
    public void Answer_GivenObject83WithAFullCount_ShouldStopAt99()
    {
        // Arrange.
        var fixture = Town(0x83);
        fixture.Record[0x40 + 3] = 0x99;

        // Act.
        Offer(fixture, '1', 0x02);

        // Assert: the original wraps to 00; the port stops at 99 (owner decision, bugs row 20).
        fixture.Record[0x40 + 3].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Answer_GivenAnotherObject_ShouldRaiseAnAttributeByFourTimesTheDigit()
    {
        // Arrange: the roll 2 picks stamina [4d] (record 0x17): 0x10 + 4 * 3 = 0x22.
        var fixture = Town(0x90);
        fixture.Record[0x17] = 0x10;

        // Act.
        string text = Offer(fixture, '3', 0x02);

        // Assert.
        text.ShouldEndWith("ALAKAZAM!");
        fixture.Record[0x17].ShouldBe((byte)0x22);
    }

    [Theory]
    [InlineData((byte)0x96, (byte)'5', (byte)0x99)]
    [InlineData((byte)0x90, (byte)'5', (byte)0x99)]
    [InlineData((byte)0x75, (byte)'5', (byte)0x95)]
    [InlineData((byte)0x38, (byte)'4', (byte)0x54)]
    [InlineData((byte)0x70, (byte)'0', (byte)0x70)]
    public void Answer_GivenAnAttributeGift_ShouldUsePlainMathCappedAt99(byte before, byte digit, byte expected)
    {
        // Arrange: the stat plus four times the digit (decimal), never above 99, whatever the original's carry chain did.
        var fixture = Town(0x90);
        fixture.Record[0x15] = before;

        // Act.
        Offer(fixture, (char)digit, 0x00);

        // Assert.
        fixture.Record[0x15].ShouldBe(expected);
    }

    [Fact]
    public void Answer_GivenAnotherObjectWithARollOfSixOrMore_ShouldOnlyThank()
    {
        // Arrange.
        var fixture = Town(0x90);
        fixture.Record[0x15] = 0x10;

        // Act.
        string text = Offer(fixture, '3', 0x06);

        // Assert.
        text.ShouldEndWith("THANK YOU VERY MUCH!");
        fixture.Record[0x15].ShouldBe((byte)0x10);
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 2)]
    public void Answer_GivenOutsideATownOfEra3_ShouldGiveNothingForObjects(int map, int era)
    {
        // Arrange.
        var fixture = Town(0x81);
        fixture.State.MapNumber = (byte)map;
        fixture.State.Era = (byte)era;

        // Act.
        string text = Offer(fixture, '9');

        // Assert.
        text.ShouldEndWith("THANK YOU VERY MUCH!");
        fixture.Record[0x40 + 9].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Answer_GivenAMonsterOnAnyLevel_ShouldTakeTheGoldAndThank(byte level)
    {
        // Arrange: 23e6 compares the number, x and y of a slot, never its level.
        var world = new DungeonWorld().Monster(7, 6, 5, kind: 1, level: level);
        world.Record[GoldHigh] = 0x09;

        // Act.
        var offer = OfferCommand.Start(world.State, Direction.East, new QueueRandom());
        offer.Answer((byte)'3');

        // Assert.
        offer.TakeText().ShouldBe("OFFER GOLD DIRECT-EAST\nHOW MUCH (*100) ? 3\nTHANK YOU VERY MUCH!");
        world.Record[GoldHigh].ShouldBe((byte)0x06);
    }
}
