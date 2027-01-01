using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.DungeonCombatFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

public sealed class AttackTests
{
    [Fact]
    public void Attack_GivenAKill_ShouldNotifyBeforeRewardsAndPayTheBonusOnlyOnExit()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 14);
        (int Type, int Coins, int Experience)? notified = null;
        run.MonsterKilled += type => notified = (type, record.Coins, record.Experience);
        random.Reseed(0);

        // Act.
        var result = run.Attack(
            record,
            1,
            []);
        int beforeExit = record.HitPoints;
        var climbed = run.Climb();
        run.AwardExitBonus(record, []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        notified.ShouldBe((2, 0, 0));
        record.Coins.ShouldBe(13);
        record.Experience.ShouldBe(7);
        run.Grid.MonsterAt((1, 2)).ShouldBe(DungeonLevel.Empty);
        run.Grid.HitsAt((1, 2)).ShouldBe(0);
        run.Grid.MonsterAt((9, 2)).ShouldBe(2);
        run.Grid.HitsAt((9, 2)).ShouldBe(14);
        beforeExit.ShouldBe(150);
        climbed.ShouldBe(DungeonCommandResult.Exited);
        record.HitPoints.ShouldBe(164);
    }

    [Theory]
    [InlineData((int)DungeonCell.Open, 50, 30, DungeonCommandResult.Hit, 13, 219)]
    [InlineData((int)DungeonCell.Door, 50, 30, DungeonCommandResult.Missed, 40, 219)]
    [InlineData((int)DungeonCell.Open, -20, 30, DungeonCommandResult.Missed, 40, 219)]
    [InlineData((int)DungeonCell.Open, 50, 2, DungeonCommandResult.StalledRoll, 40, 146)]
    public void Attack_GivenDamageBeforeTheHitRoll_ShouldPreserveWoundsAndTypedFailures(
        int current,
        int agility,
        int strength,
        DungeonCommandResult expected,
        int hits,
        int nextDraw)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(strength: strength, agility: agility);
        run.Grid[1, 1] = (DungeonCell)current;
        run.Grid[1, 2] = DungeonCell.Door;
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 40);
        random.Reseed(0);

        // Act.
        var result = run.Attack(
            record,
            1,
            []);
        int draw = random.Next(0, 255);

        // Assert.
        result.ShouldBe(expected);
        run.Grid.HitsAt((1, 2)).ShouldBe(hits);
        draw.ShouldBe(nextDraw);
        record.Experience.ShouldBe(0);
    }

    [Fact]
    public void Attack_GivenAKillWithCoinsAtTheCap_ShouldLeaveThePrefixOpenWithTheCursorAtColumnOne()
    {
        // Arrange. 0953 calls bd65 after 0761, and bd65 ends with 9fd6(1,0x18).
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        record.Earn(9999, 0);
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 14);
        random.Reseed(0);

        // Act.
        var result = run.Attack(record, 1, []);
        var open = run.TakeOpenRow();

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        open.ShouldBe(new OutOpenRow(OutText.ThouDostFind, 0));
    }

    [Theory]
    [InlineData(50, new[] { 7, 2 })]
    [InlineData(-20, new[] { 7 })]
    public void Attack_GivenASwingAndAHit_ShouldRequestSoundsSevenAndTwoOnlyWhenTheHitLands(int agility, int[] expected)
    {
        // Arrange. 0c52 plays sound 7 first; 0953 plays its sound argument only after the hit roll succeeds.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats(agility: agility);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 40);
        random.Reseed(0);

        // Act.
        run.Attack(
            record,
            1,
            []);

        // Assert.
        sounds.ShouldBe(expected);
    }

    [Fact]
    public void Attack_GivenNothingInReach_ShouldStillRequestSoundSeven()
    {
        // Arrange.
        var run = CreateRun(new DungeonRandom(0));
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        run.Grid.SetMonster((1, 2), DungeonLevel.Empty);

        // Act.
        var result = run.Attack(
            RecordWithStats(),
            1,
            []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.NoTarget);
        sounds.ShouldBe([7]);
    }
}
