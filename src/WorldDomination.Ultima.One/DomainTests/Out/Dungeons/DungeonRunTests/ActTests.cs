namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

/// <summary>OUT names, articles and coin lines (0761, b900, 3c31, 873d). Synthetic data only.</summary>
public sealed class ActTests
{
    [Fact]
    public void Act_GivenAForwardScan_ShouldMoveTheTypeOnceAndKeepTheCellHitPointsAndItem()
    {
        // Arrange.
        var run = DungeonCombatFixture.CreateRun(new DungeonRandom(0));
        var record = DungeonCombatFixture.RecordWithStats();
        run.Forward();
        run.Grid[2, 1] = DungeonCell.Door;
        run.Grid.SetMonster((1, 4), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 5), DungeonLevel.Empty);
        run.Grid.SetMonster((2, 2), 0);
        run.Grid.SetHits((2, 2), 17);
        run.Grid.SetMonster((3, 1), 3);
        run.Grid.SetMonster((3, 3), 2);
        run.Grid.SetItem((2, 3), DungeonLevel.Coffin);
        run.Grid[2, 3] = DungeonCell.Door;

        // Act.
        run.Act(record, []);

        // Assert.
        // (2,2) attacks; the monsters scanning at x=3 then move through the doors.
        run.Grid.MonsterAt((2, 1)).ShouldBe(3);
        run.Grid.MonsterAt((2, 3)).ShouldBe(2);
        run.Grid.MonsterAt((3, 1)).ShouldBe(DungeonLevel.Empty);
        run.Grid.HitsAt((2, 2)).ShouldBe(17);
        run.Grid.HitsAt((2, 3)).ShouldBe(0);
        run.Grid.ItemAt((2, 3)).ShouldBe(DungeonLevel.Coffin);
    }

    [Fact]
    public void Act_GivenAnEastwardStepAndAVerticalChaser_ShouldRespectTheMoveMarkerAndPriorStepResult()
    {
        // Arrange.
        var run = DungeonCombatFixture.CreateRun(new DungeonRandom(0));
        var record = DungeonCombatFixture.RecordWithStats();
        run.Turn((1, 0));
        run.Grid[2, 1] = DungeonCell.Open;
        run.Forward();
        run.Grid[2, 2] = DungeonCell.Open;
        run.Grid[2, 3] = DungeonCell.Open;
        run.Grid.SetMonster((1, 3), 0);
        run.Grid.SetHits((1, 3), 17);
        run.Grid.SetMonster((2, 4), 3);
        run.Grid.SetItem((2, 3), DungeonLevel.Coffin);

        // Act.
        run.Act(record, []);

        // Assert.
        run.Grid.MonsterAt((2, 3)).ShouldBe(0);
        run.Grid.MonsterAt((2, 2)).ShouldBe(DungeonLevel.Empty);
        run.Grid.MonsterAt((2, 4)).ShouldBe(3);
        run.Grid.HitsAt((1, 3)).ShouldBe(17);
        run.Grid.HitsAt((2, 3)).ShouldBe(0);
        run.Grid.ItemAt((2, 3)).ShouldBe(DungeonLevel.Coffin);
    }

    [Theory]
    [InlineData(2, 0, 145, 200, 0)]
    [InlineData(9, 1, 150, 200, 0)]
    [InlineData(16, 0, 150, 100, 0)]
    [InlineData(21, 0, 0, 200, 0)]
    public void Act_GivenAnAdjacentMonster_ShouldApplyDamageOrSpecial(
        int type,
        int armour,
        int health,
        int food,
        int readiedArmour)
    {
        // Arrange. 78 hits even with armour 1; 147 is not a mental attack.
        var random = new DungeonRandom(0);
        var run = DungeonCombatFixture.CreateRun(random);
        var record = DungeonCombatFixture.RecordWithStats();
        record.Inventory.SetReadied(OutItemKind.Armour, armour);
        record.Inventory.ChangeOwned(
            OutItemKind.Armour,
            1,
            1);
        record.Inventory.ChangeOwned(
            OutItemKind.Weapon,
            1,
            2);
        run.Grid.SetMonster((1, 2), type);
        random.Reseed(0);

        // Act.
        run.Act(record, []);

        // Assert.
        record.HitPoints.ShouldBe(health);
        record.Food.ShouldBe(food);
        record.Armour.ShouldBe(readiedArmour);
        record.Inventory.Owned(OutItemKind.Armour, 1).ShouldBe(type == 9 ? 0 : 1);
        record.Inventory.Owned(OutItemKind.Weapon, 1).ShouldBe(type == 2 ? 1 : 2);
        record.Intelligence.ShouldBe(30);
    }

    [Fact]
    public void Act_GivenAMindWhipperMentalHit_ShouldDrawDamageButOnlyChangeIntelligence()
    {
        // Arrange. Seed 6968 gives hit 179, special 2, and still draws damage at 8879.
        var random = new DungeonRandom(0);
        var run = DungeonCombatFixture.CreateRun(random);
        var record = DungeonCombatFixture.RecordWithStats();
        run.Grid.SetMonster((1, 2), 21);
        random.Reseed(6968);

        // Act.
        run.Act(record, []);
        int draw = random.Next(0, 255);

        // Assert.
        record.Intelligence.ShouldBe(20);
        record.HitPoints.ShouldBe(150);
        draw.ShouldBe(230);
    }

    [Theory]
    [InlineData(2, 0, new[] { 3, 2 })]
    [InlineData(21, 6968, new[] { 3 })]
    public void Act_GivenAnAdjacentMonster_ShouldRequestSoundThreeThenTwoOnlyForPlainDamage(int type, ushort seed, int[] expected)
    {
        // Arrange. 873d: sound 3 after the name; sound 2 only when the hit applied damage (a mind whipper's mental attack does not).
        var random = new DungeonRandom(0);
        var run = DungeonCombatFixture.CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = DungeonCombatFixture.RecordWithStats();
        run.Grid.SetMonster((1, 2), type);
        random.Reseed(seed);

        // Act.
        run.Act(record, []);

        // Assert.
        sounds.ShouldBe(expected);
    }

    [Fact]
    public void Act_GivenAnAdjacentMonster_ShouldPrintAttackedByAndHitLines()
    {
        // Arrange. 873d: "Attacked by ", the name and DS:018d, then "Hit! " (DS:01ac), the damage and DS:01d8.
        var random = new DungeonRandom(0);
        var run = OutMessageFixture.CreateRun(random);
        var record = OutMessageFixture.RecordWithStats();
        run.Grid.SetMonster((1, 2), 2);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        run.Act(record, messages);

        // Assert.
        messages[0].ShouldBe(OutText.AttackedBy + "Thief" + OutText.Exclaim);
        messages[^1].ShouldStartWith(OutText.HitPrefix);
        messages[^1].ShouldEndWith(OutText.DamageSuffix);
    }

    [Theory]
    [InlineData(3, new[] { OutText.ThiefStole + OutText.ArticleN + "Axe" })]
    [InlineData(1, new[] { OutText.ThiefStole + " Dagger" })]
    [InlineData(4, new[] { OutText.ThiefStole + " ", "Rope & Spikes" })]
    public void Act_GivenAThief_ShouldNameTheStolenWeaponWithItsArticle(int weapon, string[] expected)
    {
        // Arrange. 873d: "Thief stole a", "n " before a vowel (b900) or a space, the DS:277e name; names over 11
        // characters go on their own line.
        var random = new DungeonRandom(0);
        var run = OutMessageFixture.CreateRun(random);
        var record = OutMessageFixture.RecordWithStats();
        record.Inventory.ChangeOwned(OutItemKind.Weapon, weapon, 1);
        run.Grid.SetMonster((1, 2), 2);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        run.Act(record, messages);

        // Assert.
        messages.Skip(1).Take(expected.Length).ShouldBe(expected);
        record.Inventory.Owned(OutItemKind.Weapon, weapon).ShouldBe(0);
    }
}
