using static WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests.ShopFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class StartTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Start_GivenATransactInADungeon_ShouldGetNoResponse(bool monster)
    {
        // Arrange: with nobody there the shop tiles are tested; a monster number (1 to 7) is none of the people 40cc-41d5 know.
        var world = new DungeonWorld();
        if (monster)
        {
            world.Monster(7, 6, 5, kind: 7);
        }

        // Act.
        var talk = TalkSession.Start(world.State, Direction.East, new QueueRandom());

        // Assert.
        talk.TakeText().ShouldBe("TRANSACT-EAST\nFUNNY, NO RESPONSE!");
        talk.End.ShouldBe(TalkEnd.Normal);
    }

    [Fact]
    public void Start_GivenTheClericAndAPlayerWhoIsNotACleric_ShouldTurnThePlayerAway()
    {
        // Arrange.
        var fixture = Shop(ShopFixture.Village, 40, 40);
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
    public void Start_GivenTheClericGreeting_ShouldTestTheSexByteAgainstOneUnlessTheFixIsOn(char sex, bool fix, string title)
    {
        // Arrange.
        var fixture = Shop(ShopFixture.Village, 40, 40);
        fixture.Record[0x11] = 1;
        fixture.Record[0x10] = (byte)sex;

        // Act.
        string text = fixture.Talk(new OriginalBugs { FixClericSisterTitle = fix }).TakeText();

        // Assert.
        text.ShouldContain("WELCOME " + title);
    }

    [Fact]
    public void Start_GivenTheWizardAndAPlayerWhoIsNotAWizard_ShouldTurnThePlayerAway()
    {
        // Arrange.
        var fixture = Shop(ShopFixture.Village, 10, 40);
        fixture.Record[0x0] = (byte)'Z';

        // Act.
        string text = fixture.Talk().TakeText();

        // Assert.
        text.ShouldEndWith("Z YOU ARE NOT A WIZARD!");
    }

    [Fact]
    public void Start_GivenAWorldMap_ShouldHaveNoResponse()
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
    public void Start_GivenNobodyAndNoCounter_ShouldHaveNoResponse()
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Start_GivenACounterWithoutAShopkeeperBehindIt_ShouldHaveNoResponse()
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10).WithShopEast();
        fixture.Map[(10 * 64) + 12] = 0;
        fixture.State.Map = WorldMap.TryCreate(fixture.Map, out var map) ? map! : throw new InvalidOperationException();

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Start_GivenAShopAtTheEdgeOfTheMap_ShouldRefuseIt()
    {
        // Arrange: the target cell (64, 63) is past the end of the map buffer.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 63, 63);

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
    public void Start_GivenAPersonByTile_ShouldSayTheirLine(int tile, string expected)
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);
        fixture.PersonEast((byte)tile);

        // Act.
        var session = fixture.Talk();

        // Assert.
        session.TakeText().ShouldEndWith(expected);
        session.End.ShouldBe(TalkEnd.Normal);
    }

    [Fact]
    public void Start_GivenAPersonWithATlkObject_ShouldSayThatString()
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);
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
    public void Start_GivenAPersonWithATlkObjectOutsideTheStrings_ShouldRefuseIt(int objectByte)
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);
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
    public void Start_GivenObjectOneOnTheNinthDestinationsCastle_ShouldSetTheQuestFlag(int destination, int map, int objectByte, int expected)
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
    public void Start_GivenAHitPointPriest_ShouldTakeFiftyGoldAndRaiseHitPoints(int hitPoints, int unused, string shown, int expected)
    {
        // Arrange.
        _ = unused;
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);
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
    public void Start_GivenAHitPointPriestWithTooLittleGold_ShouldChargeNothingAndEnd()
    {
        // Arrange.
        var fixture = new TalkFixture(TalkTestsFixture.Town, 10, 10);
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
    [InlineData(10, 10, TalkTestsFixture.Town, "WEAPONS")]
    [InlineData(10, 40, TalkTestsFixture.Town, "PUB")]
    [InlineData(40, 10, TalkTestsFixture.Town, "ARMOUR")]
    [InlineData(40, 40, TalkTestsFixture.Town, "TRANSPORT")]
    [InlineData(10, 10, TalkTestsFixture.Village, "TIME AND TRAVEL")]
    [InlineData(10, 40, TalkTestsFixture.Village, "NOT A WIZARD")]
    [InlineData(40, 10, TalkTestsFixture.Village, "FOOD")]
    [InlineData(40, 40, TalkTestsFixture.Village, "NOT A CLERIC")]
    public void Start_GivenAShopByQuadrantAndMap_ShouldPickTheShop(int x, int y, int map, string marker)
    {
        // Arrange.
        var fixture = new TalkFixture((byte)map, (byte)x, (byte)y).WithShopEast();

        // Act.
        string text = fixture.Talk().TakeText();

        // Assert.
        text.ShouldContain(marker);
    }
}
