using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Talk;

public sealed class ShopTests
{
    private const byte Town = 2;
    private const byte Village = 1;

    private static TalkFixture Shop(byte map, byte x, byte y)
    {
        var fixture = new TalkFixture(map, x, y).WithShopEast();
        fixture.SetAttributes(0x20, 0x20);
        fixture.SetGold(0x09, 0x99);
        return fixture;
    }

    [Fact]
    public void Pub_Buy_AlwaysGivesGossipOneAndTakesFiveGold()
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        var random = new FixedRandom(0x99);
        var session = TalkSession.Start(fixture.State, Domain.Overworld.Direction.East, random);
        session.TakeText();

        // Act.
        session.Answer((byte)'1');

        // Assert.
        session.TakeText().ShouldBe("1\nHERE, HAVE A STRONG ONE!\nTHE BARKEEP SAYS:\nISN'T THIS A GREAT GAME?");
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x94));
        random.Calls.ShouldBe(1);
        session.End.ShouldBe(TalkEnd.Normal);
    }

    [Theory]
    [InlineData(0x00, 0)]
    [InlineData(0x01, 1)]
    [InlineData(0x06, 2)]
    [InlineData(0xff, 3)]
    public void Pub_BuyWithTheGossipRollFix_UsesTheRollMaskedWithThree(int roll, int expectedIndex)
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        var session = TalkSession.Start(fixture.State, Domain.Overworld.Direction.East, new FixedRandom((byte)roll), new OriginalBugs { FixPubBuyGossipRoll = true });
        session.TakeText();

        // Act.
        session.Answer((byte)'1');

        // Assert.
        session.TakeText().ShouldEndWith(TalkTexts.Gossip[expectedIndex]);
    }

    [Theory]
    [InlineData(0x00, 3, 3)]
    [InlineData(0x01, 3, 4)]
    [InlineData(0x80, 3, 2)]
    [InlineData(0x80, 0, 0)]
    [InlineData(0x01, 9, 0)]
    public void Pub_Tip_MovesTheGossipByTheRollAndWrapsAtTen(int roll, int tip, int expectedIndex)
    {
        // Arrange: a roll of 0 stays, a positive byte adds one, a negative byte subtracts one; 10 or more (and the wrapped 0xff) becomes 0.
        var fixture = Shop(Town, 10, 40);
        var session = TalkSession.Start(fixture.State, Domain.Overworld.Direction.East, new FixedRandom((byte)roll));
        session.TakeText();

        // Act.
        TalkFixture.Type(session, "2" + tip);

        // Assert.
        session.TakeText().ShouldEndWith("THE BARKEEP SAYS:\n" + TalkTexts.Gossip[expectedIndex]);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)(0x99 - tip)));
    }

    [Fact]
    public void Pub_OtherChoice_Ends()
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "7");

        // Assert.
        session.End.ShouldBe(TalkEnd.Normal);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x99));
    }

    [Fact]
    public void Pub_TooPoorToBuy_Aborts()
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        fixture.SetGold(0x00, 0x04);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "1");

        // Assert.
        session.End.ShouldBe(TalkEnd.NotEnoughGold);
        session.TakeText().ShouldEndWith("YOU DONT HAVE THAT MUCH!");
        fixture.Gold.ShouldBe(((byte)0x00, (byte)0x04));
    }

    [Fact]
    public void Prompt_DigitPromptIgnoresOtherKeys()
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        var session = fixture.Talk();
        session.TakeText();

        // Act.
        TalkFixture.Type(session, "xY ");

        // Assert.
        session.Prompt.ShouldBe(TalkPrompt.Digit);
        session.TakeText().ShouldBeEmpty();
    }

    [Theory]
    [InlineData('0', 0x09, 0x99, "ASK ME NO QUESTIONS,")]
    [InlineData('3', 0x06, 0x99, "BUT DISPELLING MEANS")]
    [InlineData('9', 0x00, 0x99, "MAYHAPS IF YOU FIND HIM,")]
    public void HintSeller_PaysDigitHundredAndGivesThatClue(char digit, int high, int low, string clue)
    {
        // Arrange.
        var fixture = Shop(Village, 10, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit.ToString());

        // Assert.
        session.TakeText().ShouldContain(clue);
        fixture.Gold.ShouldBe(((byte)high, (byte)low));
    }

    [Fact]
    public void HintSeller_TooPoor_Aborts()
    {
        // Arrange.
        var fixture = Shop(Village, 10, 10);
        fixture.SetGold(0x02, 0x00);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "3");

        // Assert.
        session.End.ShouldBe(TalkEnd.NotEnoughGold);
        fixture.Gold.ShouldBe(((byte)0x02, (byte)0x00));
    }

    [Fact]
    public void Food_Yes_PaysAndAddsAHundred()
    {
        // Arrange: the price of item 3 is 4 * Fib(4 + 2) = 32.
        var fixture = Shop(Village, 40, 10);
        fixture.Record[0x1d] = 0x05;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "y");

        // Assert.
        session.TakeText().ShouldEndWith("THE FOOD HERE COSTS 0032\nPER 100, WANT ONE? YES,\nNO ONIONS AND TO GO PLEASE!\nTHANK YOU, COME AGAIN!");
        fixture.Record[0x1d].ShouldBe((byte)0x06);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x67));
    }

    [Fact]
    public void Food_AnyOtherKey_SaysNo()
    {
        // Arrange.
        var fixture = Shop(Village, 40, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "n");

        // Assert.
        session.TakeText().ShouldEndWith("PER 100, WANT ONE? NO");
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x99));
    }

    [Theory]
    [InlineData(false, 0x00)]
    [InlineData(true, 0x99)]
    public void Food_FullCounter_WrapsUnlessTheFixIsOn(bool fix, int expected)
    {
        // Arrange.
        var fixture = Shop(Village, 40, 10);
        fixture.Record[0x1d] = 0x99;
        var session = fixture.Talk(new OriginalBugs { FixShopCounterWrap = fix });

        // Act.
        TalkFixture.Type(session, "Y");

        // Assert.
        fixture.Record[0x1d].ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(false, 0x00)]
    [InlineData(true, 0x99)]
    public void Armour_FullCounter_WrapsUnlessTheFixIsOn(bool fix, int expected)
    {
        // Arrange.
        var fixture = Shop(Town, 40, 10);
        fixture.Record[0x60 + 1] = 0x99;
        var session = fixture.Talk(new OriginalBugs { FixShopCounterWrap = fix });

        // Act.
        TalkFixture.Type(session, "1Y");

        // Assert.
        fixture.Record[0x60 + 1].ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(false, 0x00)]
    [InlineData(true, 0x99)]
    public void Weapons_FullCounter_WrapsUnlessTheFixIsOn(bool fix, int expected)
    {
        // Arrange.
        var fixture = Shop(Town, 10, 10);
        fixture.Record[0x40 + 1] = 0x99;
        var session = fixture.Talk(new OriginalBugs { FixShopCounterWrap = fix });

        // Act.
        TalkFixture.Type(session, "1Y");

        // Assert.
        fixture.Record[0x40 + 1].ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(false, 0x01)]
    [InlineData(true, 0x99)]
    public void ClericSpell_FullCounter_WrapsUnlessTheFixIsOn(bool fix, int expected)
    {
        // Arrange: 96 + 5 is 101, which keeps 01 without the fix.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x11] = 1;
        fixture.Record[0x80 + 1] = 0x96;
        var session = fixture.Talk(new OriginalBugs { FixShopCounterWrap = fix });

        // Act.
        TalkFixture.Type(session, "1Y");

        // Assert.
        fixture.Record[0x80 + 1].ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(false, 0x04)]
    [InlineData(true, 0x99)]
    public void WizardSpell_FullCounter_WrapsUnlessTheFixIsOn(bool fix, int expected)
    {
        // Arrange: 99 + 5 is 104, which keeps 04 without the fix.
        var fixture = Shop(Village, 10, 40);
        fixture.Record[0x11] = 2;
        fixture.Record[0x80 + 1] = 0x99;
        var session = fixture.Talk(new OriginalBugs { FixShopCounterWrap = fix });

        // Act.
        TalkFixture.Type(session, "1Y");

        // Assert.
        fixture.Record[0x80 + 1].ShouldBe((byte)expected);
    }

    [Fact]
    public void Food_PaysBeforeItChecksTheGold_AfterTheYesText()
    {
        // Arrange.
        var fixture = Shop(Village, 40, 10);
        fixture.SetGold(0x00, 0x10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "Y");

        // Assert.
        session.TakeText().ShouldEndWith("NO ONIONS AND TO GO PLEASE!\nYOU DONT HAVE THAT MUCH!");
        session.End.ShouldBe(TalkEnd.NotEnoughGold);
    }

    [Fact]
    public void Cleric_NotACleric_IsTurnedAway()
    {
        // Arrange.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x0] = (byte)'Z';
        fixture.Record[0x11] = 0;

        // Act.
        string text = fixture.Talk().TakeText();

        // Assert.
        text.ShouldEndWith("Z YOU ARE NOT A CLERIC!");
    }

    [Theory]
    [InlineData('M', false, "BROTHER ")]
    [InlineData('F', false, "BROTHER ")]
    [InlineData('F', true, "SISTER ")]
    [InlineData('M', true, "BROTHER ")]
    public void Cleric_Greeting_TestsTheSexByteAgainstOneUnlessTheFixIsOn(char sex, bool fix, string title)
    {
        // Arrange.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x11] = 1;
        fixture.Record[0x10] = (byte)sex;

        // Act.
        string text = fixture.Talk(new OriginalBugs { FixClericSisterTitle = fix }).TakeText();

        // Assert.
        text.ShouldContain("WELCOME " + title);
    }

    [Fact]
    public void Cleric_SellsFiveCharges()
    {
        // Arrange: spell 2 costs item 2: 4 * Fib(3 + 2) = 20.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x11] = 1;
        fixture.Record[0x80 + 2] = 0x03;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "2Y");

        // Assert.
        session.TakeText().ShouldEndWith("FIVE DOWN LADDERS FOR 0020\nYES, FRIEND? YES,\nI WILL TAKE 5!");
        fixture.Record[0x80 + 2].ShouldBe((byte)0x08);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x79));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("7")]
    [InlineData("9")]
    public void Cleric_MenuOutsideOneToSix_SaysFollowTheLight(string digit)
    {
        // Arrange.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x11] = 1;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit);

        // Assert.
        session.TakeText().ShouldEndWith("FOLLOW THE LIGHT, FRIEND!");
    }

    [Fact]
    public void Cleric_Declined_SaysGoodDay()
    {
        // Arrange.
        var fixture = Shop(Village, 40, 40);
        fixture.Record[0x11] = 1;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "1N");

        // Assert.
        session.TakeText().ShouldEndWith("NO\nI'M SORRY, GOOD DAY.");
    }

    [Fact]
    public void Wizard_NotAWizard_IsTurnedAway()
    {
        // Arrange.
        var fixture = Shop(Village, 10, 40);
        fixture.Record[0x0] = (byte)'Z';

        // Act.
        string text = fixture.Talk().TakeText();

        // Assert.
        text.ShouldEndWith("Z YOU ARE NOT A WIZARD!");
    }

    [Theory]
    [InlineData('3', 3, "UP LADDER")]
    [InlineData('4', 7, "MAGIC MISSILE")]
    [InlineData('6', 9, "KILL")]
    public void Wizard_MenuNumbersFourToSixSkipThreeSpells(char digit, int spell, string name)
    {
        // Arrange.
        var fixture = Shop(Village, 10, 40);
        fixture.Record[0x11] = 2;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit + "Y");

        // Assert.
        session.TakeText().ShouldContain("FIVE " + name + "S FOR ");
        fixture.Record[0x80 + spell].ShouldBe((byte)0x05);
        session.TakeText().ShouldBeEmpty();
    }

    [Fact]
    public void Wizard_Declined_SaysNoThenGoodbye()
    {
        // Arrange.
        var fixture = Shop(Village, 10, 40);
        fixture.Record[0x11] = 2;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "1N");

        // Assert.
        session.TakeText().ShouldEndWith("LUTFEN EVET? NO!\nUGURLA OLSUN!");
    }

    [Fact]
    public void Wizard_Bought_SaysGuleGule()
    {
        // Arrange.
        var fixture = Shop(Village, 10, 40);
        fixture.Record[0x11] = 2;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "1Y");

        // Assert.
        session.TakeText().ShouldEndWith("YES\nGULE GULE!");
    }

    [Fact]
    public void Armour_Yes_EchoesTheKeyPaysDoublePriceAndCountsOne()
    {
        // Arrange: armour 2 is item 4: 4 * Fib(5 + 2) = 52.
        var fixture = Shop(Town, 40, 10);
        fixture.Record[0x60 + 2] = 0x09;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "2Y");

        // Assert.
        session.TakeText().ShouldEndWith("AH! YES! LEATHER\nFOR YOU ONLY 0052\nHOW 'BOUT IT? Y\nSOLD!");
        fixture.Record[0x60 + 2].ShouldBe((byte)0x10);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x47));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("7")]
    public void Armour_MenuOutsideOneToSix_ThanksTheBuyer(string digit)
    {
        // Arrange.
        var fixture = Shop(Town, 40, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit);

        // Assert.
        session.TakeText().ShouldEndWith("THANKS FOR COMING BY...");
    }

    [Fact]
    public void Armour_Declined_SaysOhWell()
    {
        // Arrange.
        var fixture = Shop(Town, 40, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "1n");

        // Assert.
        session.TakeText().ShouldEndWith("HOW 'BOUT IT? N\nOH, WELL.");
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x99));
    }

    [Theory]
    [InlineData('1', "A DAGGER")]
    [InlineData('8', "A PHASER")]
    public void Weapons_Yes_CountsOneOfThatWeapon(char digit, string name)
    {
        // Arrange.
        var fixture = Shop(Town, 10, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit + "Y");

        // Assert.
        session.TakeText().ShouldContain("AH! YES! " + name);
        fixture.Record[0x40 + (digit - '0')].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("9")]
    public void Weapons_ZeroOrNine_ThanksTheBuyer(string digit)
    {
        // Arrange.
        var fixture = Shop(Town, 10, 10);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, digit);

        // Assert.
        session.TakeText().ShouldEndWith("THANKS FOR COMING BY...");
        session.End.ShouldBe(TalkEnd.Normal);
    }

    [Fact]
    public void Transport_Yes_SetsTheHorseAvatar()
    {
        // Arrange: item 4 costs 52.
        var fixture = Shop(Town, 40, 40);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "Y");

        // Assert.
        session.TakeText().ShouldEndWith("I SELL YOU HORSE 0052\nGOLD, DEAL, OK? --- Y\n\nRIDE SWIFTLY!");
        fixture.State.AvatarTile.ShouldBe((byte)0x22);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x47));
    }

    [Fact]
    public void Transport_No_KeepsTheAvatarAndTheGold()
    {
        // Arrange.
        var fixture = Shop(Town, 40, 40);
        byte before = fixture.State.AvatarTile;
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "N");

        // Assert.
        session.TakeText().ShouldEndWith("N\n\nO.K. BYE THEN...");
        fixture.State.AvatarTile.ShouldBe(before);
        fixture.Gold.ShouldBe(((byte)0x09, (byte)0x99));
    }
}
