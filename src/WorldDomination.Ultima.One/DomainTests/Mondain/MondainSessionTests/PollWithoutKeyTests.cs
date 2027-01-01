using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainAnimationFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The per-poll frames drawn by 1477: hazard, gem glow and boss body.</summary>
public sealed class PollWithoutKeyTests
{
    [Fact]
    public void PollWithoutKey_GivenASpawnedHazard_ShouldShowFramesFourteenToNineteenThenErase()
    {
        // Arrange. The scripted rolls spawn a hazard at (2,4); boss-animation rolls (1,200) return 150.
        var rolls = new Queue<int>([150, 35, 1, 1, 2, 2, 255, 150, 150, 150, 150, 150, 150, 150]);
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(10, 5), new(18, 8), 800),
            MondainFixture.Player(100, 800),
            (_, _) => rolls.Dequeue());
        var hazard = new MondainPosition(2, 4);

        // Act.
        encounter.Attack(null);
        var frames = new List<int> { encounter.DisplayTileAt(hazard) };
        for (int poll = 0; poll < 7; poll++)
        {
            encounter.PollWithoutKey();
            frames.Add(encounter.DisplayTileAt(hazard));
        }

        // Assert. The spawn shows tile 14; each poll draws 14 + DS:0130 and increments it; at 6 it erases the cell.
        frames.ShouldBe([14, 14, 15, 16, 17, 18, 19, 0]);
    }

    [Fact]
    public void PollWithoutKey_GivenThePlayerHasApproachedTheGem_ShouldGlowSixToTenAndBack()
    {
        // Arrange.
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(12, 4), new(2, 2), 800),
            MondainFixture.Player(100, 800));

        // Act.
        encounter.Move(OutDirection.East);
        var frames = new List<int>();
        for (int poll = 0; poll < 10; poll++)
        {
            encounter.PollWithoutKey();
            frames.Add(encounter.DisplayTileAt(Gem));
        }

        // Assert. DS:0190 climbs 1..5 and falls back; the gem tile is DS:0190 + 5.
        frames.ShouldBe([6, 7, 8, 9, 10, 9, 8, 7, 6, 7]);
    }

    [Theory]
    [InlineData(50, 3)]
    [InlineData(100, 2)]
    [InlineData(200, 2)]
    public void PollWithoutKey_GivenAStandingBoss_ShouldPickFrameZeroOrOneFromARollOfOneToTwoHundred(
        int roll,
        int expectedTile)
    {
        // Arrange. 1477 stores (roll < 100) in DS:0242 and draws 2 + DS:0242.
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(4, 4), new(8, 8), 800),
            MondainFixture.Player(100, 800),
            (_, _) => roll);

        // Act.
        encounter.PollWithoutKey();

        // Assert.
        encounter.BossTile.ShouldBe(expectedTile);
        encounter.DisplayTileAt(encounter.Boss).ShouldBe(expectedTile);
    }

    [Fact]
    public void PollWithoutKey_GivenAFleeingBoss_ShouldCycleThroughThreeFrames()
    {
        // Arrange. At 300 HP the first command turns Mondain into the fleeing body (tiles 11-13).
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(4, 4), new(8, 8), 300),
            MondainFixture.Player(100, 800));
        encounter.Pass();
        var tiles = new List<int> { encounter.BossTile };

        // Act.
        for (int poll = 0; poll < 5; poll++)
        {
            encounter.PollWithoutKey();
            tiles.Add(encounter.BossTile);
        }

        // Assert. DS:0242 runs 0, 1, 2, 0 and so on.
        tiles.ShouldBe([11, 12, 13, 11, 12, 13]);
    }

    [Fact]
    public void PollWithoutKey_GivenACollapsedBoss_ShouldKeepTheBaseTile()
    {
        // Arrange. A zero-HP boss collapses on the first command; its frame resets to 0.
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(4, 4), new(8, 8), 0),
            MondainFixture.Player(100, 800));
        encounter.Pass();

        // Act.
        encounter.PollWithoutKey();

        // Assert.
        encounter.Form.ShouldBe(MondainForm.Collapsed);
        encounter.BossTile.ShouldBe(4);
    }

    [Fact]
    public void PollWithoutKey_GivenTheIdleLimit_ShouldDispatchPassOnlyAt1500()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            Player(100, 0));

        // Act.
        bool early = Enumerable.Range(1, 1499).Any(_ => encounter.PollWithoutKey());
        bool onLimit = encounter.PollWithoutKey();

        // Assert.
        early.ShouldBeFalse();
        onLimit.ShouldBeTrue();
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.PollWithoutKey().ShouldBeFalse();
    }
}
