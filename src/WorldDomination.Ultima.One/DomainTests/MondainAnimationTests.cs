using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The per-poll frames drawn by 1477: hazard, gem glow and boss body.</summary>
public sealed class MondainAnimationTests
{
    private static readonly MondainPosition Gem = new(14, 4);

    [Fact]
    public void Poll_SpawnedHazard_ShowsFramesFourteenToNineteenThenErases()
    {
        // Arrange. The scripted rolls spawn a hazard at (2,4); boss-animation rolls (1,200) return 150.
        var rolls = new Queue<int>([150, 35, 1, 1, 2, 2, 255, 150, 150, 150, 150, 150, 150, 150]);
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(10, 5), new(18, 8), 800),
            MondainTests.Player(100, 800),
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
    public void Poll_AfterApproachingTheGem_GlowsSixToTenAndBack()
    {
        // Arrange.
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(12, 4), new(2, 2), 800),
            MondainTests.Player(100, 800));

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

    [Fact]
    public void Refuse_Hyperjump_StartsTheGlowWithoutWakingMondain()
    {
        // Arrange.
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(4, 4), new(2, 2), 800),
            MondainTests.Player(100, 800));
        int before = encounter.DisplayTileAt(Gem);

        // Act.
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();

        // Assert.
        before.ShouldBe(6);
        encounter.DisplayTileAt(Gem).ShouldBe(7);
        encounter.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void ReadyItem_RestartsTheGlowCycle()
    {
        // Arrange. 13a3 sets DS:0190 and DS:0192 back to 1 after the redraw that follows 41cf.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x60, 1);
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(12, 4), new(2, 2), 800),
            player);
        encounter.Move(OutDirection.East);
        for (int poll = 0; poll < 3; poll++)
        {
            encounter.PollWithoutKey();
        }

        int midCycle = encounter.DisplayTileAt(Gem);

        // Act.
        encounter.ReadyWeapon(0);

        // Assert.
        midCycle.ShouldBe(8);
        encounter.DisplayTileAt(Gem).ShouldBe(6);
    }

    [Fact]
    public void Get_DestroyedGem_StopsGlowing()
    {
        // Arrange.
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(13, 4), new(2, 2), 800),
            MondainTests.Player(100, 800));
        encounter.Move(OutDirection.North);
        encounter.Move(OutDirection.South);

        // Act.
        encounter.Get();
        encounter.PollWithoutKey();

        // Assert.
        encounter.DisplayTileAt(Gem).ShouldBe(0);
    }

    [Theory]
    [InlineData(50, 3)]
    [InlineData(100, 2)]
    [InlineData(200, 2)]
    public void Poll_StandingBoss_PicksFrameZeroOrOneFromRoll1To200(
        int roll,
        int expectedTile)
    {
        // Arrange. 1477 stores (roll < 100) in DS:0242 and draws 2 + DS:0242.
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(4, 4), new(8, 8), 800),
            MondainTests.Player(100, 800),
            (_, _) => roll);

        // Act.
        encounter.PollWithoutKey();

        // Assert.
        encounter.BossTile.ShouldBe(expectedTile);
        encounter.DisplayTileAt(encounter.Boss).ShouldBe(expectedTile);
    }

    [Fact]
    public void Poll_FleeingBoss_CyclesThroughThreeFrames()
    {
        // Arrange. At 300 HP the first command turns Mondain into the fleeing body (tiles 11-13).
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(4, 4), new(8, 8), 300),
            MondainTests.Player(100, 800));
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
    public void Poll_CollapsedBoss_KeepsTheBaseTile()
    {
        // Arrange. A zero-HP boss collapses on the first command; its frame resets to 0.
        var encounter = MondainTests.Start(
            MondainTests.Executable(new(4, 4), new(8, 8), 0),
            MondainTests.Player(100, 800));
        encounter.Pass();

        // Act.
        encounter.PollWithoutKey();

        // Assert.
        encounter.Form.ShouldBe(MondainForm.Collapsed);
        encounter.BossTile.ShouldBe(4);
    }
}
