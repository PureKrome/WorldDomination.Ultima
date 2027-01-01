using static WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests.ShopFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests;

public sealed class AnswerTests
{
    [Fact]
    public void Answer_GivenThePubAndABuy_ShouldAlwaysGiveGossipOneAndTakeFiveGold()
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
    public void Answer_GivenThePubBuyWithTheGossipRollFix_ShouldUseTheRollMaskedWithThree(int roll, int expectedIndex)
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
    public void Answer_GivenThePubTipAndARoll_ShouldMoveTheGossipByTheRollAndWrapAtTen(int roll, int tip, int expectedIndex)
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
    public void Answer_GivenThePubAndAnotherChoice_ShouldEnd()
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
    public void Answer_GivenThePubAndTooLittleGoldToBuy_ShouldAbort()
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

    [Theory]
    [InlineData('0', 0x09, 0x99, "ASK ME NO QUESTIONS,")]
    [InlineData('3', 0x06, 0x99, "BUT DISPELLING MEANS")]
    [InlineData('9', 0x00, 0x99, "MAYHAPS IF YOU FIND HIM,")]
    public void Answer_GivenTheHintSellerAndADigit_ShouldPayDigitHundredAndGiveThatClue(char digit, int high, int low, string clue)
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
    public void Answer_GivenTheHintSellerAndTooLittleGold_ShouldAbort()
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
    public void Answer_GivenFoodAndYes_ShouldPayAndAddAHundred()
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
    public void Answer_GivenFoodAndAnyOtherKey_ShouldSayNo()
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
    public void Answer_GivenFoodAndAFullCounter_ShouldWrapUnlessTheFixIsOn(bool fix, int expected)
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
    public void Answer_GivenArmourAndAFullCounter_ShouldWrapUnlessTheFixIsOn(bool fix, int expected)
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
    public void Answer_GivenWeaponsAndAFullCounter_ShouldWrapUnlessTheFixIsOn(bool fix, int expected)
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
    public void Answer_GivenAClericSpellAndAFullCounter_ShouldWrapUnlessTheFixIsOn(bool fix, int expected)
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
    public void Answer_GivenAWizardSpellAndAFullCounter_ShouldWrapUnlessTheFixIsOn(bool fix, int expected)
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
    public void Answer_GivenFoodAndYes_ShouldPayBeforeItChecksTheGoldAfterTheYesText()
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
    public void Answer_GivenTheClericAndAYes_ShouldSellFiveCharges()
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
    public void Answer_GivenTheClericAndAMenuNumberOutsideOneToSix_ShouldSayFollowTheLight(string digit)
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
    public void Answer_GivenTheClericAndTheOfferIsDeclined_ShouldSayGoodDay()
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

    [Theory]
    [InlineData('3', 3, "UP LADDER")]
    [InlineData('4', 7, "MAGIC MISSILE")]
    [InlineData('6', 9, "KILL")]
    public void Answer_GivenTheWizardAndMenuNumbersFourToSix_ShouldSkipThreeSpells(char digit, int spell, string name)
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
    public void Answer_GivenTheWizardAndTheOfferIsDeclined_ShouldSayNoThenGoodbye()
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
    public void Answer_GivenTheWizardAndTheSpellIsBought_ShouldSayGuleGule()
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
    public void Answer_GivenArmourAndYes_ShouldEchoTheKeyPayDoublePriceAndCountOne()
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
    public void Answer_GivenArmourAndAMenuNumberOutsideOneToSix_ShouldThankTheBuyer(string digit)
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
    public void Answer_GivenArmourAndTheOfferIsDeclined_ShouldSayOhWell()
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
    public void Answer_GivenWeaponsAndYes_ShouldCountOneOfThatWeapon(char digit, string name)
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
    public void Answer_GivenWeaponsAndZeroOrNine_ShouldThankTheBuyer(string digit)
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
    public void Answer_GivenTransportAndYes_ShouldSetTheHorseAvatar()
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
    public void Answer_GivenTransportAndNo_ShouldKeepTheAvatarAndTheGold()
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
