using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.DungeonCombatFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

public sealed class UnlockTests
{
    [Theory]
    [InlineData(0, DungeonCommandResult.Trapped, 149, 0, DungeonLevel.Chest)]
    [InlineData(3, DungeonCommandResult.Looted, 150, 9, 0)]
    public void Unlock_GivenLowAgility_ShouldLetOnlyAThiefBypassTheTrap(
        int characterClass,
        DungeonCommandResult expected,
        int health,
        int coins,
        int item)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(agility: 20, characterClass: characterClass);
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);

        // Act.
        var result = run.Unlock(record, []);

        // Assert.
        result.ShouldBe(expected);
        record.HitPoints.ShouldBe(health);
        record.Coins.ShouldBe(coins);
        run.Grid.ItemAt(run.Position).ShouldBe(item);
    }

    [Fact]
    public void Unlock_GivenCoinsAtTheCap_ShouldPrintNothingAfterThePrefixAndLeaveItOpen()
    {
        // Arrange. 1351 prints "Thou dost find: " (DS:01c7) before 0761; a gain capped to 0 prints nothing in 0761, so no
        // line is finished and the cursor stays after the prefix.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(agility: 20, characterClass: 3);
        record.Earn(9999, 0);
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        var result = run.Unlock(record, messages);
        var open = run.TakeOpenRow();
        var taken = run.TakeOpenRow();

        // Assert.
        result.ShouldBe(DungeonCommandResult.Looted);
        record.Coins.ShouldBe(9999);
        messages.ShouldBeEmpty();
        open.ShouldBe(new OutOpenRow(OutText.ThouDostFind, OutText.ThouDostFind.Length));
        taken.ShouldBe(default);
    }

    [Fact]
    public void Unlock_GivenNoChestAndATrap_ShouldRequestSoundsOneAndTwo()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats(agility: 20);
        var none = run.Unlock(record, []);
        int[] noneSounds = [.. sounds];
        sounds.Clear();
        var messages = new List<string>();
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);

        // Act.
        var trapped = run.Unlock(record, messages);

        // Assert.
        none.ShouldBe(DungeonCommandResult.NothingToOpen);
        noneSounds.ShouldBe([1]);
        trapped.ShouldBe(DungeonCommandResult.Trapped);
        sounds.ShouldBe([2]);
        messages.ShouldBe([OutText.SetOffTrap]);
    }
}
