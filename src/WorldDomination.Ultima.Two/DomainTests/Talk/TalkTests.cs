using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Talk;

public sealed class TalkTests
{
    private const byte Town = 2;
    private const byte Village = 1;

    [Fact]
    public void Talk_OnAWorldMap_HasNoResponse()
    {
        // Arrange.
        var fixture = new TalkFixture(0, 10, 10);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.End.ShouldBe(TalkEnd.Normal);
        session.TakeText().ShouldBe("TRANSACT-EAST\nFUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Talk_NobodyAndNoCounter_HasNoResponse()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Talk_CounterWithoutAShopkeeperBehindIt_HasNoResponse()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10).WithShopEast();
        fixture.Map[(10 * 64) + 12] = 0;
        fixture.State.Map = WorldMap.TryCreate(fixture.Map, out var map) ? map! : throw new InvalidOperationException();

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Talk_ShopAtTheEdgeOfTheMap_IsRefused()
    {
        // Arrange: the target cell (64, 63) is past the end of the map buffer.
        var fixture = new TalkFixture(Town, 63, 63);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.End.ShouldBe(TalkEnd.Refused);
    }

    [Theory]
    [InlineData(0x60, "A GUARD SAYS:\nPAY YOUR TAXES!")]
    [InlineData(0x64, "A JESTER SINGS:\nHO HO HO!")]
    [InlineData(0x68, "A MERCHANT SAYS:\nWILL YOU BUY MY APPLES?")]
    [InlineData(0xf0, "A FIGHTER SAYS:\nUGH, ME TOUGH!")]
    [InlineData(0xf4, "A CLERIC SAYS:\nBELIEVE!")]
    [InlineData(0xf8, "A WIZARD SAYS:\nHEX-E-POO-HEX-ON-YOU!")]
    [InlineData(0xfc, "A THIEF SAYS:\nPSST, WANNA BUY A WATCH?")]
    [InlineData(0x10, "FUNNY, NO RESPONSE!")]
    public void Talk_PersonByTile_SaysTheirLine(int tile, string expected)
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.PersonEast((byte)tile);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith(expected);
        session.End.ShouldBe(TalkEnd.Normal);
    }

    [Fact]
    public void Talk_PersonWithATlkObject_SaysThatString()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.State.Talk = [0, .. "FIRST"u8, 0, .. "SECOND"u8, 0];
        fixture.PersonEast(0x20, 0x82);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("SECOND");
    }

    [Theory]
    [InlineData(0x80)]
    [InlineData(0x84)]
    public void Talk_PersonWithATlkObjectOutsideTheStrings_IsRefused(int objectByte)
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.State.Talk = [0, .. "FIRST"u8, 0, .. "SECOND"u8, 0];
        fixture.PersonEast(0x20, (byte)objectByte);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.End.ShouldBe(TalkEnd.Refused);
        session.TakeText().ShouldBe("TRANSACT-EAST\n");
    }

    [Theory]
    [InlineData(9, 3, 0x81, 1)]
    [InlineData(9, 3, 0x82, 0)]
    [InlineData(9, 2, 0x81, 0)]
    [InlineData(8, 3, 0x81, 0)]
    public void Talk_ObjectOneOnTheNinthDestinationsCastle_SetsTheQuestFlag(int destination, int map, int objectByte, int expected)
    {
        // Arrange: the quest flag is read at 3d17 (EARN THE RING).
        var fixture = new TalkFixture((byte)map, 10, 10);
        fixture.State.Destination = (byte)destination;
        fixture.State.Talk = [0, .. "A"u8, 0, .. "B"u8, 0];
        fixture.PersonEast(0x20, (byte)objectByte);

        // Act.
        fixture.Talk();

        // Assert.
        fixture.Record[0x36].ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(0x10, 0x0300, "0300", 0x13)]
    [InlineData(0x60, 0x0000, "0200", 0x62)]
    [InlineData(0x80, 0x0000, "0100", 0x81)]
    [InlineData(0x99, 0x0000, "0000", 0x99)]
    public void Talk_HitPointPriest_TakesFiftyGoldAndRaisesHitPoints(int hitPoints, int unused, string shown, int expected)
    {
        // Arrange.
        _ = unused;
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.Record[0x1b] = (byte)hitPoints;
        fixture.Record[0x0] = (byte)'A';
        fixture.SetGold(0x01, 0x00);
        fixture.PersonEast(0x6c);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("WELCOME MY CHILD A\nFIRST MY 50 G.P. TRIBUTE!\nAND FOR IT I RAISE THEE " + shown);
        fixture.Record[0x1b].ShouldBe((byte)expected);
        fixture.Gold.ShouldBe(((byte)0x00, (byte)0x50));
    }

    [Fact]
    public void Talk_HitPointPriestWithTooLittleGold_ChargesNothingAndEnds()
    {
        // Arrange.
        var fixture = new TalkFixture(Town, 10, 10);
        fixture.SetGold(0x00, 0x49);
        fixture.PersonEast(0x6c);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.End.ShouldBe(TalkEnd.NotEnoughGold);
        session.TakeText().ShouldEndWith("YOU DONT HAVE THAT MUCH!");
        fixture.Gold.ShouldBe(((byte)0x00, (byte)0x49));
    }

    [Theory]
    [InlineData(10, 10, Town, "WEAPONS")]
    [InlineData(10, 40, Town, "PUB")]
    [InlineData(40, 10, Town, "ARMOUR")]
    [InlineData(40, 40, Town, "TRANSPORT")]
    [InlineData(10, 10, Village, "TIME AND TRAVEL")]
    [InlineData(10, 40, Village, "NOT A WIZARD")]
    [InlineData(40, 10, Village, "FOOD")]
    [InlineData(40, 40, Village, "NOT A CLERIC")]
    public void Talk_ShopByQuadrantAndMap_PicksTheShop(int x, int y, int map, string marker)
    {
        // Arrange.
        var fixture = new TalkFixture((byte)map, (byte)x, (byte)y).WithShopEast();

        // Act.
        string text = fixture.Talk().TakeText();

        // Assert.
        text.ShouldContain(marker);
    }
}
