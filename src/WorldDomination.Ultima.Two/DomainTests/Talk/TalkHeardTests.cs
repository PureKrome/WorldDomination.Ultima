using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Talk;

// U2-H4 (#269): the conversation T)alk reports for the log.
public sealed class TalkHeardTests
{
    private const byte Town = 2;

    [Theory]
    [InlineData(0x60, "GUARD", "A GUARD SAYS:\nPAY YOUR TAXES!")]
    [InlineData(0x64, "JESTER", "A JESTER SINGS:\nHO HO HO!")]
    [InlineData(0x68, "MERCHANT", "A MERCHANT SAYS:\nWILL YOU BUY MY APPLES?")]
    [InlineData(0xf0, "FIGHTER", "A FIGHTER SAYS:\nUGH, ME TOUGH!")]
    [InlineData(0xf4, "CLERIC", "A CLERIC SAYS:\nBELIEVE!")]
    [InlineData(0xf8, "WIZARD", "A WIZARD SAYS:\nHEX-E-POO-HEX-ON-YOU!")]
    [InlineData(0xfc, "THIEF", "A THIEF SAYS:\nPSST, WANNA BUY A WATCH?")]
    public void Heard_PersonByTile_IsTheRoleAndItsLine(int tile, string person, string text)
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.PersonEast((byte)tile);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.Heard.ShouldBe(new Conversation(person, text));
    }

    [Fact]
    public void Heard_TlkPerson_IsThePersonNumberedByTheString()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.State.Talk = [0, .. "FIRST"u8, 0, .. "SECOND"u8, 0];
        fixture.PersonEast(0x20, 0x82);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.Heard.ShouldBe(new Conversation("PERSON 2", "SECOND"));
    }

    [Fact]
    public void Heard_HitPointPriest_IsWhatTheyPrintedAfterTheCommand()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.Record[0x0] = (byte)'A';
        fixture.SetGold(0x01, 0x00);
        fixture.PersonEast(0x6c);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.Heard.ShouldBe(new Conversation("HIT-POINT PRIEST", "WELCOME MY CHILD A\nFIRST MY 50 G.P. TRIBUTE!\nAND FOR IT I RAISE THEE 0300"));
    }

    [Fact]
    public void Heard_HitPointPriestWithTooLittleGold_IsWhatTheyPrinted()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.Record[0x0] = (byte)'A';
        fixture.SetGold(0x00, 0x49);
        fixture.PersonEast(0x6c);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.Heard!.Value.Person.ShouldBe("HIT-POINT PRIEST");
        session.Heard.Value.Text.ShouldEndWith("YOU DONT HAVE THAT MUCH!");
    }

    [Theory]
    [InlineData('3', 0x06, 0x99, "BUT DISPELLING MEANS\nTHAT YOU MUST HAVE THE RING.")]
    [InlineData('0', 0x09, 0x99, "ASK ME NO QUESTIONS,\nI'LL TELL YOU NO LIES.")]
    public void Heard_ClueSellerAfterThePriceIsAnswered_IsTheOracleAndTheClueBought(char digit, int high, int low, string clue)
    {
        // Arrange.
        var fixture = new TalkFixture(1, 10, 10);
        fixture.WithShopEast();
        fixture.SetGold(0x09, 0x99);
        var session = fixture.Talk();
        session.Heard.ShouldBeNull();

        // Act.
        TalkFixture.Type(session, digit.ToString());

        // Assert.
        session.Heard.ShouldBe(new Conversation("ORACLE", clue));
        fixture.Gold.ShouldBe(((byte)high, (byte)low));
    }

    [Fact]
    public void Heard_ClueSellerWithTooLittleGold_IsNothing()
    {
        // Arrange.
        var fixture = new TalkFixture(1, 10, 10);
        fixture.WithShopEast();
        fixture.SetGold(0x02, 0x00);
        var session = fixture.Talk();

        // Act.
        TalkFixture.Type(session, "3");

        // Assert.
        session.Heard.ShouldBeNull();
    }

    [Theory]
    [InlineData(2, 10, 10)]
    [InlineData(1, 10, 10)]
    [InlineData(2, 10, 40)]
    [InlineData(2, 40, 10)]
    [InlineData(2, 40, 40)]
    [InlineData(1, 10, 40)]
    public void Heard_ShopsAndTheirMenus_AreNotConversations(int map, int x, int y)
    {
        // Arrange.
        var fixture = new TalkFixture((byte)map, (byte)x, (byte)y);
        fixture.WithShopEast();

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.Heard.ShouldBeNull();
    }

    [Fact]
    public void Heard_NobodyThere_AnUnknownTileOrARefusal_IsNothing()
    {
        // Arrange and act.
        var empty = new TalkFixture(Town, 10, 10).Talk();
        var unknown = new TalkFixture(Town, 10, 10);
        unknown.PersonEast(0x10);
        var refused = new TalkFixture(Town, 10, 10);
        refused.State.Talk = [0, .. "A"u8, 0];
        refused.PersonEast(0x20, 0x84);

        // Assert.
        empty.Heard.ShouldBeNull();
        unknown.Talk().Heard.ShouldBeNull();
        refused.Talk().Heard.ShouldBeNull();
    }

    [Fact]
    public void People_RoleOfAnotherTile_IsNull()
    {
        TalkPeople.Role(0x10).ShouldBeNull();
        TalkPeople.TalkFilePerson(12).ShouldBe("PERSON 12");
    }
}
