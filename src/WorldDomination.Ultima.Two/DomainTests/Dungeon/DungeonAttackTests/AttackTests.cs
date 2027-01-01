using static WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonAttackTests.DungeonAttackFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonAttackTests;

public sealed class AttackTests
{
    [Fact]
    public void Attack_GivenAnEmptyCellAhead_ShouldMissWithoutDrawing()
    {
        // Arrange.
        var world = Armed();
        var random = new QueueRandom();

        // Act.
        var step = DungeonAttack.Attack(world.State, random);

        // Assert.
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        random.Calls.ShouldBe(0);
    }

    [Theory]
    [InlineData(0x7f, CombatEventKind.MonsterHit)]
    [InlineData(0x80, CombatEventKind.PlayerMissed)]
    public void Attack_GivenHalfTheRandomByteIsBelowAgility_ShouldHit(int roll, CombatEventKind expected)
    {
        // Arrange.
        var world = Armed().Monster(1, 6, 5, 3);

        // Act.
        var step = DungeonAttack.Attack(world.State, new QueueRandom((byte)roll));

        // Assert.
        step.Events.Single().Kind.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0x40, 0x36)]
    [InlineData(10, 0)]
    public void Attack_GivenAMonsterWithEnoughHealth_ShouldSurvive(int health, int left)
    {
        // Arrange.
        var world = Armed().Monster(1, 6, 5, 3, (byte)health);

        // Act.
        var step = DungeonAttack.Attack(world.State, new QueueRandom(0));

        // Assert.
        step.Events.Single().ShouldBe(new CombatEvent(CombatEventKind.MonsterHit, 1, 3));
        world.State.Monsters[2, 1].ShouldBe((byte)left);
    }

    [Theory]
    [InlineData(0xff, 0xff, 0x17, 0x07)]
    [InlineData(0x08, 0x08, 0x01, 0x00)]
    public void Attack_GivenAKill_ShouldClearTheMonsterAndPayTheReward(int goldRoll, int experienceRoll, int gold, int experience)
    {
        // Arrange.
        var world = Armed().Cell(6, 5, 0x20).Monster(1, 6, 5, 3, health: 9);

        // Act.
        var step = DungeonAttack.Attack(world.State, new QueueRandom(0, (byte)goldRoll, (byte)experienceRoll));

        // Assert.
        step.Events.Single().ShouldBe(new CombatEvent(CombatEventKind.MonsterKilled, 1, 3, (byte)gold, (byte)experience));
        world.Cells.CellAt(0, 6, 5).ShouldBe((byte)0x20);
        world.State.Monsters[3, 1].ShouldBe((byte)0);
        world.State.Monsters[0, 1].ShouldBe((byte)6);
        world.Record[DungeonAttackFixture.Gold + 1].ShouldBe((byte)gold);
        world.Record[Experience + 1].ShouldBe((byte)experience);
    }

    [Theory]
    [InlineData(0, CombatEventKind.PlayerMissed)]
    [InlineData(3, CombatEventKind.MonsterHit)]
    public void Attack_GivenAHigherSlotOnAnotherLevel_ShouldEndTheSearchOnlyWhenTheComparedByteIsZero(int otherLevel, CombatEventKind expected)
    {
        // Arrange.
        var world = Armed(level: 2).Monster(1, 6, 5, 3);
        world.State.Monsters[0, 5] = 6;
        world.State.Monsters[1, 5] = 5;
        world.State.Monsters[4, 5] = (byte)otherLevel;

        // Act.
        var step = DungeonAttack.Attack(world.State, new QueueRandom(0));

        // Assert.
        step.Events.Single().Kind.ShouldBe(expected);
    }

    [Fact]
    public void Attack_GivenTheAvatarIsParalysed_ShouldStillSwing()
    {
        // Arrange.
        var world = Armed().Monster(1, 6, 5, 3);
        world.State.AttackBlockTimer = 3;

        // Act.
        var step = DungeonAttack.Attack(world.State, new QueueRandom(0));

        // Assert.
        step.Events.Single().Kind.ShouldBe(CombatEventKind.MonsterHit);
    }

    [Fact]
    public void Attack_GivenTheWorldMap_ShouldThrow()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(2);

        // Act.
        var act = () => DungeonAttack.Attack(state, new QueueRandom());

        // Assert.
        act.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
