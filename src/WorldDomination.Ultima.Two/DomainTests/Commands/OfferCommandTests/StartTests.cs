using static WorldDomination.Ultima.Two.DomainTests.Commands.OfferCommandTests.OfferFixture;
using static WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests.DungeonLetterCommandsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.OfferCommandTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class StartTests
{
    [Fact]
    public void Start_GivenNobodyThere_ShouldAskToWhom()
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
    public void Start_GivenATownWithTheDungeonLevelFix_ShouldStillFindThePerson()
    {
        // Arrange: outside towers and dungeons array 4 is the tile under the person, not a level.
        var fixture = Town(0x01);
        for (int slot = 1; slot < 32; slot++)
        {
            fixture.State.Monsters[4, slot] = 0x5a;
        }

        // Act.
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom(), new OriginalBugs { FixDungeonOfferLevel = true });

        // Assert.
        command.Prompting.ShouldBe(OfferPrompt.Digit);
    }

    [Fact]
    public void Start_GivenAPersonThere_ShouldAskHowMuch()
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
    public void Start_GivenNobodyThereInADungeon_ShouldAskToWhom()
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
    [InlineData(4)]
    [InlineData(5)]
    public void Start_GivenTheFixAndTheMonsterIsOnAnotherLevel_ShouldAskToWhomAndKeepTheGold(byte map)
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
    public void Start_GivenTheFixAndAMonsterIsOnThisLevelToo_ShouldFindItBehindTheHigherSlot()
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
}
