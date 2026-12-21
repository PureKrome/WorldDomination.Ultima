using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class OfferTests
{
    private const string Asking = "OFFER GOLD DIRECT-EAST\nHOW MUCH (*100) ? ";

    // A person east of the player in a town of era 3, with 0999 gold.
    private static TalkFixture Town(byte objectByte)
    {
        var fixture = new TalkFixture(2, 20, 20);
        fixture.State.Era = 3;
        fixture.SetGold(0x09, 0x99);
        fixture.PersonEast(0x40, objectByte);
        return fixture;
    }

    private static string Offer(TalkFixture fixture, char digit, params byte[] random)
    {
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom(random));
        command.TakeText();
        command.Answer((byte)digit);
        return command.TakeText();
    }

    [Fact]
    public void Start_NobodyThere_AsksToWhom()
    {
        // Arrange.
        var fixture = new TalkFixture(2, 20, 20);

        // Act.
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom());

        // Assert.
        command.TakeText().ShouldBe("OFFER GOLD DIRECT-EAST\nOFFER TO WHOM?");
        command.Prompting.ShouldBe(OfferPrompt.None);
        command.End.ShouldBe(CommandEnd.Completed);
    }

    [Fact]
    public void Start_APersonThere_AsksHowMuch()
    {
        // Arrange.
        var fixture = Town(0x05);

        // Act.
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom());

        // Assert.
        command.TakeText().ShouldBe(Asking);
        command.Prompting.ShouldBe(OfferPrompt.Digit);
    }

    [Fact]
    public void Answer_OtherKeysAreIgnoredAndADigitEchoes()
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
    public void Answer_ForAPlainPerson_TakesTheGoldAndThanks()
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
    public void Answer_NotEnoughGold_BeepsAndKeepsTheGold()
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
    public void Answer_ZeroGold_StillAnswers()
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
    public void Answer_Object81_GivesTheQuickSwordForFiveHundredOrMore(char digit, string reply, int sword)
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
    public void Answer_Object82WithoutTheQuest_SaysEarnTheRing()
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
    public void Answer_Object82WithTheQuest_GivesTheRing()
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
    public void Answer_Object82WithALittleGold_OnlyThanks()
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
    public void Answer_Object83_GivesAWeaponWhateverTheGold(char digit)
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
    public void Answer_Object83WithAFullCount_WrapsUnlessFixed()
    {
        // Arrange.
        var faithful = Town(0x83);
        faithful.Record[0x40 + 3] = 0x99;
        var fixedUp = Town(0x83);
        fixedUp.Record[0x40 + 3] = 0x99;

        // Act.
        Offer(faithful, '1', 0x02);
        var command = OfferCommand.Start(fixedUp.State, Direction.East, new FixedRandom(0x02), new OriginalBugs { FixFoundCounterWrap = true });
        command.Answer((byte)'1');

        // Assert.
        faithful.Record[0x40 + 3].ShouldBe((byte)0x00);
        fixedUp.Record[0x40 + 3].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Answer_OtherObject_RaisesAnAttributeByFourTimesTheDigit()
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

    [Fact]
    public void Answer_AnAttributeNearTheTop_GetsAStrayCarryUnlessFixed()
    {
        // Arrange: 96 + 5 carries (0x01), and each later ADC adds the previous carry once more: 0x01, 0x07, 0x12 (0x0c adjusted), 0x17; the true sum would be 16 with the carry dropped.
        var faithful = Town(0x90);
        faithful.Record[0x15] = 0x96;
        var fixedUp = Town(0x90);
        fixedUp.Record[0x15] = 0x96;

        // Act.
        Offer(faithful, '5', 0x00);
        var command = OfferCommand.Start(fixedUp.State, Direction.East, new FixedRandom(0x00), new OriginalBugs { FixOfferAttributeGift = true });
        command.Answer((byte)'5');

        // Assert.
        faithful.Record[0x15].ShouldBe((byte)0x17);
        fixedUp.Record[0x15].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Answer_TheFixedGift_IsAPlainDecimalSumBelowTheCap()
    {
        // Arrange.
        var fixture = Town(0x90);
        fixture.Record[0x16] = 0x38;

        // Act.
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom(0x01), new OriginalBugs { FixOfferAttributeGift = true });
        command.Answer((byte)'4');

        // Assert: 38 + 16 = 54.
        fixture.Record[0x16].ShouldBe((byte)0x54);
    }

    [Fact]
    public void Answer_OtherObjectWithARollOfSixOrMore_OnlyThanks()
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
    public void Answer_OutsideATownOfEra3_ObjectsGiveNothing(int map, int era)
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
}
