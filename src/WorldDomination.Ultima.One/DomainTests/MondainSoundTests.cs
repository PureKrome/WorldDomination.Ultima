using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </summary>
public sealed class MondainSoundTests
{
    private const int Flag = 0x38;

    [Fact]
    public void SoundFlagClear_RequestsNothing()
    {
        // Arrange. The default record has the flag off, so 053d skips 3d20.
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Unrecognized();
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Noise_TogglesTheFlagThatGatesEverySound()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 7), 800);

        // Act. N turns it on (0576 itself plays nothing), the next N turns it off again.
        encounter.Noise();
        var afterOn = encounter.TakeSounds();
        encounter.Unrecognized();
        var whileOn = encounter.TakeSounds();
        encounter.Noise();
        encounter.Unrecognized();
        var afterOff = encounter.TakeSounds();

        // Assert.
        afterOn.ShouldBeEmpty();
        whileOn.ShouldBe([1]);
        afterOff.ShouldBeEmpty();
    }

    [Fact]
    public void TakeSounds_ClearsTheQueue()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));
        encounter.Unrecognized();

        // Act.
        var first = encounter.TakeSounds();
        var second = encounter.TakeSounds();

        // Assert.
        first.ShouldBe([1]);
        second.ShouldBeEmpty();
    }

    [Fact]
    public void Pass_PlaysNothing()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Pass();

        // Assert. 0551 only prints.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(MondainRefusal.Board)]
    [InlineData(MondainRefusal.Steal)]
    [InlineData(MondainRefusal.Xit)]
    public void Refuse_PlaysSoundOne(MondainRefusal refusal)
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. Every refusal goes through 117e.
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Move_Floor_PlaysTheStepSound()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBe([4]);
    }

    [Fact]
    public void Move_Wall_PlaysSoundZero()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7), wall: new(3, 4));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBe([0]);
    }

    [Fact]
    public void Move_Boss_BurnsWithSoundZeroThenTwo()
    {
        // Arrange.
        var encounter = Loud(new(6, 4), new(7, 4));

        // Act.
        encounter.Move(OutDirection.East);

        // Assert. 0696 plays 0 before "Burned!" and 2 after the damage line.
        encounter.TakeSounds().ShouldBe([0, 2]);
    }

    [Fact]
    public void Get_NoGem_PlaysSoundOne()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Get();

        // Assert.
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Get_Gem_PlaysFiveHitSounds()
    {
        // Arrange.
        var encounter = Loud(new(13, 4), new(2, 2));

        // Act.
        encounter.Get();

        // Assert.
        encounter.TakeSounds().ShouldBe([2, 2, 2, 2, 2]);
    }

    [Fact]
    public void Attack_RangeZeroWeapon_PlaysSoundOne()
    {
        // Arrange.
        byte[] player = Player();
        MondainTests.Word(player, 0x2a, 4);
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 7), 800, Loud(player));

        // Act.
        encounter.Attack(null);

        // Assert.
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Attack_CancelledDirection_PlaysNothing()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Attack(null);

        // Assert. 09c0 prints "nothing" without calling 0944.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Attack_Fired_PlaysSoundSevenBeforeTheTrace()
    {
        // Arrange. The boss is dormant and out of reach, so only the weapon is heard.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Attack(OutDirection.North);

        // Assert.
        encounter.TakeSounds().ShouldBe([7]);
    }

    [Fact]
    public void Cast_MissileHit_PlaysFiveThenTwoThenTheBossCast()
    {
        // Arrange. The lowest rolls succeed, hit and let the standing boss cast a missing mind blaster.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(7, 4),
            800,
            Loud(MondainMessageTests.Caster(3, 1)),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Cast(OutDirection.East);

        // Assert. 0831 plays 5, 0831 plays 2 on the hit, then 16e0 plays 5 after the spell name.
        encounter.TakeSounds().ShouldBe([5, 2, 5]);
    }

    [Fact]
    public void Cast_MissileWithoutDirection_PlaysSixTwice()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageTests.Caster(3)));

        // Act.
        encounter.Cast(null);

        // Assert. 0d32 plays 6, then 0e56 plays it again with "Failed!".
        encounter.TakeSounds().ShouldBe([6, 6]);
    }

    [Fact]
    public void Cast_CreateWithoutDirection_PlaysSixOnce()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageTests.Caster(8)));

        // Act.
        encounter.Cast(null);

        // Assert. 0b07 returns success, so 0e56 plays nothing more.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Theory]
    [InlineData(8, OutDirection.West)]
    [InlineData(9, OutDirection.West)]
    public void Cast_BlockSpellSucceeds_PlaysFive(
        int spell,
        OutDirection direction)
    {
        // Arrange. Destroy needs a block at the target, so the arena puts one there.
        var exe = MondainTests.Fixture(new(4, 4), new(8, 8), 800);
        if (spell == 9)
        {
            MondainTests.Tile(exe, new(3, 4), MondainArena.Block);
        }

        var encounter = MondainTests.Start(
            exe,
            Loud(MondainMessageTests.Caster(spell, 1)),
            (low, _) => low);

        // Act.
        encounter.Cast(direction);

        // Assert.
        encounter.TakeSounds().ShouldBe([5]);
    }

    [Fact]
    public void Cast_BlinkAndKill_PlayFive()
    {
        // Arrange.
        var blink = MondainMessageTests.Begin(
            new(4, 4), new(7, 7), 800, Loud(MondainMessageTests.Caster(7, 1)), roll: (low, _) => low);
        var kill = MondainMessageTests.Begin(
            new(4, 4), new(7, 4), 800, Loud(MondainMessageTests.Caster(10, 1)), roll: (low, _) => low);

        // Act.
        blink.Cast();
        kill.Cast();

        // Assert. Blink plays 5 before "Done."; Kill plays 5 after the incantation.
        blink.TakeSounds().ShouldBe([5]);
        kill.TakeSounds().Take(1).ShouldBe([5]);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(1)]
    public void Cast_FailedSpell_PlaysSixOnce(int spell)
    {
        // Arrange. Blink needs a roll below 160 and the maximum roll is 249; spell 1 has no handler.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageTests.Caster(spell)));

        // Act.
        encounter.Cast();

        // Assert.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Fact]
    public void Cast_UnstockedSpell_PlaysSix()
    {
        // Arrange.
        byte[] player = Loud(MondainMessageTests.Caster(7));
        MondainTests.Word(player, 0x80 + 7 * 2, 0);
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Fact]
    public void Pass_BossMelee_PlaysThreeThenTwoOnAHit()
    {
        // Arrange. An adjacent standing boss attacks; the lowest roll hits.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(Player()),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert. 1664 plays 3 after "Attacked by Mondain!", 161e plays 2 after "Hit! n damage!".
        encounter.TakeSounds().ShouldBe([3, 2]);
    }

    [Fact]
    public void Pass_BossMelee_PlaysOnlyThreeOnAMiss()
    {
        // Arrange. Stamina 400 drives the hit threshold below zero, so every roll misses.
        byte[] player = Loud(Player());
        MondainTests.Word(player, 0x1c, 400);
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(5, 4),
            800,
            player,
            active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.TakeSounds().ShouldBe([3]);
    }

    [Fact]
    public void Get_WithCollapsedBoss_PlaysThreeVictoryTonesEvenWithSoundOff()
    {
        // Arrange. 1ea8 forces the flag on, but the five hit sounds before it respect the clear flag.
        var encounter = MondainMessageTests.Begin(new(13, 4), new(2, 2), 0);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
        encounter.TakeSounds().ShouldBe([5, 5, 5]);
    }

    [Fact]
    public void Ztats_RunsTheEnemyTurnOnlyAfterTheScreens()
    {
        // Arrange. The adjacent boss would attack as soon as the turn ends.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(Player()),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Ztats();
        var duringScreens = encounter.TakeSounds();
        int messagesDuringScreens = encounter.Messages.Count;
        encounter.ResumeAfterZtats();

        // Assert. 21d4 shows the screens (478e) before 186f.
        duringScreens.ShouldBeEmpty();
        messagesDuringScreens.ShouldBe(1);
        encounter.TakeSounds().ShouldBe([3, 2]);
        encounter.Messages.ShouldContain("Attacked by Mondain!");
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, null)]
    [InlineData(2, 5)]
    public void BossSpell_PlaysSoundFiveAndOnlyPsionicShockFlashes(
        int spell,
        int? flash)
    {
        // Arrange. 16e0 names the spell, then plays 5 (psionic shock wraps it in 4031 and 3ff9); the hit rolls miss.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(8, 4),
            800,
            Loud(Player()),
            roll: (low, high) => high == 238 ? 234 + spell : low == 1 && high == 255 ? 1 : low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.TakeSounds().First().ShouldBe(5); // A landed magic missile adds the hit sound 2 after it.
        encounter.FlashSound.ShouldBe(flash);
    }

    [Fact]
    public void BossTurn_ChantingAndWalking_PlayNoSoundOrFlash()
    {
        // Arrange. 186f and 19c8 call neither 053d nor 4031; the dormant roll below 17 chants.
        var dormant = MondainMessageTests.Begin(new(4, 4), new(8, 4), 800, Loud(Player()), roll: (low, _) => low);
        var awake = MondainMessageTests.Begin(
            new(4, 4),
            new(12, 4),
            800,
            Loud(Player()),
            roll: (low, high) => low == 1 && high == 255 ? 255 : low,
            active: true);

        // Act.
        dormant.Pass();
        awake.Pass();

        // Assert.
        dormant.Messages.ShouldContain("You hear a strange chanting!");
        dormant.TakeSounds().ShouldBeEmpty();
        dormant.FlashSound.ShouldBeNull();
        awake.TakeSounds().ShouldBeEmpty();
        awake.FlashSound.ShouldBeNull();
    }

    [Fact]
    public void Ztats_NextCommandFinishesThePostponedTurn()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(Player()),
            roll: (low, _) => low,
            active: true);
        encounter.Ztats();

        // Act.
        encounter.Pass();

        // Assert. The turn after Z (3, 2) runs before Pass's own turn (3, 2).
        encounter.TakeSounds().ShouldBe([3, 2, 3, 2]);
    }

    private static MondainSession Loud(
        MondainPosition player,
        MondainPosition boss,
        MondainPosition? wall = null) => MondainMessageTests.Begin(
        player,
        boss,
        800,
        Loud(Player()),
        wall: wall);

    private static byte[] Player()
    {
        byte[] player = MondainTests.Player(100, 800);
        return player;
    }

    private static byte[] Loud(byte[] player)
    {
        MondainTests.Word(player, Flag, 1);
        return player;
    }
}
