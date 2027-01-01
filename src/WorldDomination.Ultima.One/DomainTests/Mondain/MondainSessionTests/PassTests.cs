using WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class PassTests
{
    [Fact]
    public void Pass_GivenAPassCommand_ShouldPrintPassAndScrollTheMessageArea()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.Pass();
        encounter.Pass();

        // Assert. 3c7c leaves the newest line on row 23 and the cursor on an empty row 24.
        encounter.Messages.ShouldBe(["Pass"]);
        encounter.Log.ShouldBe(["", "Pass", "Pass", ""]);
    }

    [Fact]
    public void Pass_GivenTheBossIsBesideThePlayer_ShouldPrintTheAttackAndTheHitNumber()
    {
        // Arrange. 1664: roll(1,255) <= (185 - 0 + 0) * 2 hits; damage is 100 / 32 + roll(1,20).
        var encounter = Begin(new(4, 4), new(5, 4), 800, active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Attacked by Mondain!", "Hit! 23 damage!"]);
        encounter.Health.ShouldBe(77);
    }

    [Fact]
    public void Pass_GivenTheBossIsBesideThePlayerAndMisses_ShouldPrintMissed()
    {
        // Arrange. The hit needs a roll of at most (185 - Stamina / 2 + armour * 8) * 2, which negative armour defeats.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x2e, -30);
        var encounter = Begin(new(4, 4), new(5, 4), 800, player, active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Attacked by Mondain!", "Missed!"]);
        encounter.Health.ShouldBe(100);
    }

    [Theory]
    [InlineData(0, "magic missile!", "Hit! 100 damage!")]
    [InlineData(1, "mind blaster!", "Hit!  Stats are reduced!")]
    [InlineData(2, "psionic shock!", "Hit! 156 damage!")]
    public void Pass_GivenTheBossCastsAtRange_ShouldPrintTheSpellAndItsEffect(
        int spell,
        string name,
        string effect)
    {
        // Arrange. roll(1,238) % 3 picks the spell; the 1..255 reach roll is 1, every other roll its maximum.
        var encounter = Begin(
            new(4, 4),
            new(8, 4),
            800,
            roll: (low, high) => high == 238 ? 234 + spell : low == 1 && high == 255 ? 1 : high,
            active: true,
            health: 5000);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Mondain casts " + name, effect]);
    }

    [Fact]
    public void Pass_GivenTheBossSpellFails_ShouldPrintMissed()
    {
        // Arrange. Psionic shock needs a roll above 140; 1 misses.
        var encounter = Begin(
            new(4, 4),
            new(8, 4),
            800,
            roll: (low, high) => high == 238 ? 236 : low == 1 && high == 255 ? 1 : low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Mondain casts psionic shock!", "Missed!"]);
    }

    [Fact]
    public void Pass_GivenNoWinYet_ShouldHaveNoEnding()
    {
        // Arrange.
        var encounter = MondainScreenFixture.Start(new(4, 4), new(7, 7), health: 100);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Ending.ShouldBeNull();
    }

    [Fact]
    public void Pass_GivenAnIdlePass_ShouldPlayNothing()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Pass();

        // Assert. 0551 only prints.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Pass_GivenTheBossMeleesAndHits_ShouldPlayThreeThenTwo()
    {
        // Arrange. An adjacent standing boss attacks; the lowest roll hits.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(MondainSoundFixture.Player()),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert. 1664 plays 3 after "Attacked by Mondain!", 161e plays 2 after "Hit! n damage!".
        encounter.TakeSounds().ShouldBe([3, 2]);
    }

    [Fact]
    public void Pass_GivenTheBossMeleesAndMisses_ShouldPlayOnlyThree()
    {
        // Arrange. Stamina 400 drives the hit threshold below zero, so every roll misses.
        byte[] player = Loud(MondainSoundFixture.Player());
        MondainFixture.Word(player, 0x1c, 400);
        var encounter = MondainMessageFixture.Begin(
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

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, null)]
    [InlineData(2, 5)]
    public void Pass_GivenEachBossSpell_ShouldPlaySoundFiveAndOnlyPsionicShockFlash(
        int spell,
        int? flash)
    {
        // Arrange. 16e0 names the spell, then plays 5 (psionic shock wraps it in 4031 and 3ff9); the hit rolls miss.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(8, 4),
            800,
            Loud(MondainSoundFixture.Player()),
            roll: (low, high) => high == 238 ? 234 + spell : low == 1 && high == 255 ? 1 : low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.TakeSounds().First().ShouldBe(5); // A landed magic missile adds the hit sound 2 after it.
        encounter.FlashSound.ShouldBe(flash);
    }

    [Fact]
    public void Pass_GivenTheBossIsChantingOrWalking_ShouldPlayNoSoundOrFlash()
    {
        // Arrange. 186f and 19c8 call neither 053d nor 4031; the dormant roll below 17 chants.
        var dormant = MondainMessageFixture.Begin(new(4, 4), new(8, 4), 800, Loud(MondainSoundFixture.Player()), roll: (low, _) => low);
        var awake = MondainMessageFixture.Begin(
            new(4, 4),
            new(12, 4),
            800,
            Loud(MondainSoundFixture.Player()),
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

    [Theory]
    [InlineData(-1, 800)]
    [InlineData(400, -1)]
    public void Pass_GivenDeathWords_ShouldReturnOnlyLossWithAnOpaqueRecord(int health, int food)
    {
        // Arrange.
        byte[] player = MondainFixture.Player(health, food);
        player[0x333] = 0xa9;
        player[0xaf] = 0x7c;
        Word(player, 0x4c, 3);
        var departure = new OutTransfer(Handoff, new PlayerRecord(player));
        var encounter = MondainSession.Start(
            departure,
            Build(Fixture(
                new(4, 4),
                new(18, 8),
                800)),
            High);
        var expected = (byte[])player.Clone();
        Word(expected, 0x16, 0);
        Word(expected, 0x28, 0);

        // Act.
        var action = encounter.Pass();
        var outcome = encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        var after = encounter.Get();

        // Assert.
        action.ShouldBe(MondainAction.Passed);
        after.ShouldBe(MondainAction.Ignored);
        outcome.Outlook.Handoff.ShouldBe(Handoff);
        outcome.Outlook.Record.Bytes.ToArray().ShouldBe(expected);
        departure.Record.Bytes.ToArray().ShouldBe(player);
    }

    [Theory]
    [InlineData(300, 100)]
    [InlineData(240, 93)]
    public void Pass_GivenAnActiveBossCast_ShouldResistWithWisdomPlusHalfIntelligence(
        int resistRoll,
        int expectedHealth)
    {
        // Arrange. 16e0 tests roll(1..255) < (0xc3 - (Wisdom + Intelligence / 2)) * 2 = 250; Charisma is unused.
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x1e, 0);
        Word(player, 0x20, 20);
        Word(player, 0x22, 100);
        var executable = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        executable.Active = true;
        var rolls = new Queue<int>([150, 200, 100, 3, resistRoll, 7]);
        var encounter = MondainFixture.Start(
            executable,
            player,
            (_, _) => rolls.Dequeue());

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Health.ShouldBe(expectedHealth);
        rolls.Count.ShouldBe(resistRoll < 250 ? 0 : 1);
    }

    [Theory]
    [InlineData(1, "You hear a strange chanting!")]
    [InlineData(16, "You hear a strange chanting!")]
    [InlineData(17, null)]
    [InlineData(200, null)]
    public void Pass_GivenADormantBoss_ShouldRollOnceAndPrintTheChantingMessageBelowSeventeen(
        int roll,
        string? expected)
    {
        // Arrange. 186f: while DS:0246 is zero, roll(1..200) < 0x11 prints the string at DS:05df.
        var executable = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        var calls = new List<(int Low, int High)>();
        var encounter = MondainFixture.Start(
            executable,
            MondainFixture.Player(100, 800),
            (low, high) =>
            {
                calls.Add((low, high));
                return roll;
            });

        // Act.
        encounter.Pass();
        string? first = encounter.Messages.Count > 1 ? encounter.Messages[^1] : null;
        encounter.Pass();

        // Assert.
        first.ShouldBe(expected);
        // Each command polls 1477 (boss frame) and then 186f rolls once.
        calls.ShouldBe([(1, 200), (1, 200), (1, 200), (1, 200)]);
    }
}
