using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.Domain.TimeDoors;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class DungeonLetterCommandsTests
{
    private const int Keys = 0x2f;
    private const int GoldHigh = 0x22;

    [Theory]
    [InlineData(4, Direction.North, "NORTH")]
    [InlineData(4, Direction.East, "EAST")]
    [InlineData(5, Direction.South, "SOUTH")]
    [InlineData(5, Direction.West, "WEST")]
    public void Unlock_FindsNoDoorAndKeepsTheKeys(byte map, Direction direction, string word)
    {
        // Arrange: walls and hidden doors all round, as in the shipped maps.
        var world = new DungeonWorld(map: map).Cell(6, 5, 0xe0).Cell(4, 5, 0x80).Cell(5, 4, 0xc0).Cell(5, 6, 0x80);
        world.Record[Keys] = 0x03;

        // Act.
        var result = UnlockCommand.Run(world.State, direction);

        // Assert.
        result.ShouldBe(new CommandResult($"UNLOCK DIRECTION-{word}\nNO DOOR THERE!", CommandEnd.Beeped));
        world.Record[Keys].ShouldBe((byte)0x03);
    }

    [Fact]
    public void Unlock_ReadsTheMapAs64Wide_NotTheCellAhead()
    {
        // Arrange: a 0xa0 byte in the cell ahead, byte 0x56, is not the byte 433a compares.
        var world = new DungeonWorld().Cell(6, 5, 0xa0);
        world.Record[Keys] = 0x03;

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.End.ShouldBe(CommandEnd.Beeped);
        world.Cells.CellAt(0, 6, 5).ShouldBe((byte)0xa0);
    }

    [Fact]
    public void Unlock_ADoorByteAtThe64WideAddress_BecomesTwiceThePlayersCell()
    {
        // Arrange: byte 0x146 is level 1, x 6, y 4. The player's own cell, [14] in a dungeon, is a ladder up (0x10).
        var world = new DungeonWorld().Cell(6, 4, 0xa0, level: 1).Cell(5, 5, 0x10);
        world.Record[Keys] = 0x10;

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert: 0x10 * 2 = 0x20, and 10 keys less 1 is 09 in decimal digits.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST", CommandEnd.Completed));
        world.Cells.CellAt(1, 6, 4).ShouldBe((byte)0x20);
        world.Record[Keys].ShouldBe((byte)0x09);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Steal_HasNoLuck_WithOneRandomByte(byte map)
    {
        // Arrange: a random byte whose low three bits are not 0 leaves 113a out.
        var world = new DungeonWorld(map: map).Monster(3, 6, 5, kind: 2);
        var before = world.State.Monsters.ToBytes();
        var random = new QueueRandom(0x01);

        // Act.
        var result = StealCommand.Run(world.State, Direction.East, random);

        // Assert.
        result.ShouldBe(new CommandResult("STEAL DIRECT-EAST\nNO LUCK!", CommandEnd.Completed));
        random.Calls.ShouldBe(1);
        world.State.Monsters.ToBytes().ShouldBe(before);
    }

    [Fact]
    public void Steal_WithBadLuck_MarksEightSlotsAndLeavesTheMonstersAlone()
    {
        // Arrange: random and 7 = 0 calls 113a, which has no test that keeps a dungeon out.
        var world = new DungeonWorld().Monster(3, 6, 5, kind: 2, health: 0x40);
        var before = world.State.Monsters.ToBytes();

        // Act.
        StealCommand.Run(world.State, Direction.East, new QueueRandom(0x08));

        // Assert: array 5 (bytes 0xa0 to 0xa7) becomes 1. The dungeon keeps x, y, health, number and level in arrays 0 to 4.
        var after = world.State.Monsters.ToBytes();
        after[..0xa0].ShouldBe(before[..0xa0]);
        after[0xa0..0xa8].ShouldAllBe(value => value == 1);
        after[0xa8..].ShouldBe(before[0xa8..]);
    }

    [Fact]
    public void Steal_AShopAtThe64WideAddress_StillHasNoLuck()
    {
        // Arrange: a sign-bit byte at 0x146 and 0x68 at 0x147 pass the tile tests; both luck rolls pass too, but only maps 1 and 2 have loot (3fb2-3fbb).
        var world = new DungeonWorld().Cell(6, 4, 0x80, level: 1).Cell(7, 4, 0x68, level: 1);
        var random = new QueueRandom(0x00, 0x00, 0x01);

        // Act.
        var result = StealCommand.Run(world.State, Direction.East, random);

        // Assert.
        result.ShouldBe(new CommandResult("STEAL DIRECT-EAST\nNO LUCK!", CommandEnd.Completed));
        random.Calls.ShouldBe(3);
    }

    [Fact]
    public void Offer_NobodyThere_AsksToWhom()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var offer = OfferCommand.Start(world.State, Direction.North, new QueueRandom());

        // Assert.
        offer.TakeText().ShouldBe("OFFER GOLD DIRECT-NORTH\nOFFER TO WHOM?");
        offer.Prompting.ShouldBe(OfferPrompt.None);
        offer.End.ShouldBe(CommandEnd.Completed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Offer_AMonsterOnAnyLevel_TakesTheGoldAndThanks(byte level)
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

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Offer_FixedAndTheMonsterIsOnAnotherLevel_AsksToWhomAndKeepsTheGold(byte map)
    {
        // Arrange: bugs row 26.
        var world = new DungeonWorld(map: map).Monster(7, 6, 5, kind: 1, level: 3);
        world.Record[GoldHigh] = 0x09;

        // Act.
        var offer = OfferCommand.Start(world.State, Direction.East, new QueueRandom(), new OriginalBugs { FixDungeonOfferLevel = true });
        offer.Answer((byte)'3');

        // Assert.
        offer.TakeText().ShouldBe("OFFER GOLD DIRECT-EAST\nOFFER TO WHOM?");
        offer.Prompting.ShouldBe(OfferPrompt.None);
        world.Record[GoldHigh].ShouldBe((byte)0x09);
    }

    [Fact]
    public void Offer_FixedAndAMonsterIsOnThisLevelToo_FindsItBehindTheHigherSlot()
    {
        // Arrange: the search runs from slot 31 down, so it meets the monster on level 3 first.
        var world = new DungeonWorld().Monster(9, 6, 5, kind: 2, level: 3).Monster(7, 6, 5, kind: 1, level: 0);
        world.Record[GoldHigh] = 0x09;

        // Act.
        var offer = OfferCommand.Start(world.State, Direction.East, new QueueRandom(), new OriginalBugs { FixDungeonOfferLevel = true });
        offer.Answer((byte)'3');

        // Assert.
        offer.TakeText().ShouldBe("OFFER GOLD DIRECT-EAST\nHOW MUCH (*100) ? 3\nTHANK YOU VERY MUCH!");
        world.Record[GoldHigh].ShouldBe((byte)0x06);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Transact_GetsNoResponse(bool monster)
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

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Launch_And_Enter_DoNothingInside(byte map)
    {
        // Arrange.
        var world = new DungeonWorld(map: map);

        // Act.
        var launch = RocketLaunch.Launch(world.State, new QueueRandom());
        var enter = world.State.Enter();

        // Assert.
        launch.Outcome.ShouldBe(LaunchOutcome.NotAVehicle);
        launch.Text.ShouldBe("LAUNCH WHAT?");
        enter.Outcome.ShouldBe(EnterOutcome.AlreadyInside);
        world.State.MapNumber.ShouldBe(map);
    }

    [Fact]
    public void NegateTime_UsesTheCoin_AndTheCountStandsStillInside()
    {
        // Arrange: item 13 is the strange coin, [e3], record byte 0xad.
        var world = new DungeonWorld();
        world.Record[0xad] = 0x01;

        // Act.
        bool used = NegateTime.Run(world.State).Used;
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        used.ShouldBeTrue();
        world.Record[0xad].ShouldBe((byte)0);
        world.State.NegateTimeTimer.ShouldBe((byte)20);
    }
}
