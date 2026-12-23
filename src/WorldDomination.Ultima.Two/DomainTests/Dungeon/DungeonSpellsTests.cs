using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

public sealed class DungeonSpellsTests
{
    private const int Experience = 0x20;
    private const int Readied = 0x2d;
    private const int Wand = 0xa1;

    private static DungeonWorld Ready(DungeonWorld world, int spell)
    {
        world.Record[Wand] = 1;
        world.Record[Readied] = (byte)spell;
        world.Record[TalkOffsets.Spells + spell] = 2;
        return world;
    }

    private static DungeonSpellResult Cast(DungeonWorld world, params byte[] random) => DungeonSpells.Cast(world.State, new QueueRandom(random));

    [Theory]
    [InlineData(0, 1, 2, DungeonSpellOutcome.NeedWandOrStaff)]
    [InlineData(1, 0, 2, DungeonSpellOutcome.NothingReady)]
    [InlineData(1, 1, 0, DungeonSpellOutcome.NoCharge)]
    public void Cast_WithoutWhatItNeeds_UsesNoCharge(int wands, int spell, int charges, DungeonSpellOutcome expected)
    {
        // Arrange.
        var world = new DungeonWorld();
        world.Record[Wand] = (byte)wands;
        world.Record[Readied] = (byte)spell;
        world.Record[TalkOffsets.Spells + 1] = (byte)charges;

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(expected);
        world.Record[TalkOffsets.Spells + 1].ShouldBe((byte)charges);
    }

    [Fact]
    public void Light_LightsTheTorchAndUsesACharge()
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 1);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Lit);
        world.State.StepToggle.ShouldBe((byte)0x96);
        world.Record[TalkOffsets.Spells + 1].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(5, 2, 4)]
    [InlineData(5, 3, 2)]
    [InlineData(4, 2, 2)]
    [InlineData(4, 3, 4)]
    public void LadderSpells_ChangeTheLevel(int map, int spell, int level)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(level: 3, map: (byte)map), spell);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.LevelChanged);
        world.State.DungeonLevel.ShouldBe((byte)level);
    }

    // The player is at (5, 5) facing east: (4, 5) is behind, (5, 5) is where the player arrives.
    [Theory]
    [InlineData(4, false, DungeonSpellOutcome.Failed)]
    [InlineData(4, true, DungeonSpellOutcome.LevelChanged)]
    [InlineData(5, false, DungeonSpellOutcome.LevelChanged)]
    [InlineData(5, true, DungeonSpellOutcome.Failed)]
    public void LadderSpells_TestTheCellBehindUnlessFixed(int wallX, bool fixedCell, DungeonSpellOutcome expected)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(level: 3), 2).Cell((byte)wallX, 5, 0x80, level: 4);
        var bugs = new OriginalBugs { FixDungeonLadderSpell = fixedCell };

        // Act.
        var result = DungeonSpells.Cast(world.State, new QueueRandom(), bugs);

        // Assert.
        result.Outcome.ShouldBe(expected);
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(4, 3)]
    public void LadderSpells_PastLevelFifteen_Fail(int map, int spell)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(level: 15, map: (byte)map), spell);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Failed);
        world.State.DungeonLevel.ShouldBe((byte)15);
    }

    [Theory]
    [InlineData(5, 3)]
    [InlineData(4, 2)]
    [InlineData(5, 5)]
    public void LeavingSpells_ReturnToTheWorld(int map, int spell)
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, (byte)map, fill: 0);
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(2, (byte)map, 7, 8);
        state.PlayerBytes[Wand] = 1;
        state.PlayerBytes[Readied] = (byte)spell;
        state.PlayerBytes[TalkOffsets.Spells + spell] = 1;

        // Act.
        var result = DungeonSpells.Cast(state, new QueueRandom());

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Left);
        state.MapNumber.ShouldBe((byte)0);
    }

    [Fact]
    public void Leave_WithTheWorldMapMissing_Faults()
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 5);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Faulted);
        result.Fault.ShouldNotBeNull();
        world.State.MapNumber.ShouldBe((byte)5);
    }

    [Theory]
    [InlineData(0x80)]
    [InlineData(0xc0)]
    [InlineData(0xe0)]
    public void RemoveWall_ClearsAWallOrDoorAhead(int cell)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 4).Cell(6, 5, (byte)cell);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.WallRemoved);
        world.Cells.CellAt(0, 6, 5).ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(5, 1, 0x00)]
    [InlineData(1, 0xff, 0x80)]
    public void RemoveWall_OpenCellOrEdge_Fails(int x, int facing, int cell)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 4);
        world.State.X = (byte)x;
        world.State.FacingX = (byte)facing;
        world.Cell((byte)(x + (sbyte)(byte)facing), 5, (byte)cell);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Failed);
    }

    [Theory]
    [InlineData(6, 0, DungeonSpellOutcome.MonsterKilled)]
    [InlineData(9, 0, DungeonSpellOutcome.MonsterKilled)]
    [InlineData(6, 0x80, DungeonSpellOutcome.Failed)]
    public void PrayerAndKill_KillTheMonsterAhead(int spell, int firstRoll, DungeonSpellOutcome expected)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), spell).Monster(1, 6, 5, 3);

        // Act.
        var result = Cast(world, (byte)firstRoll);

        // Assert.
        result.Outcome.ShouldBe(expected);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(9)]
    public void SpellsAtTheMonsterAhead_WithNoneThere_Fail(int spell)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), spell);

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.Failed);
    }

    [Theory]
    // The last ADC carries only for 0x75: there the damage is 8. Otherwise one more point than the damage byte is taken.
    [InlineData(0x01, 0x40, 0x1f)]
    [InlineData(0x90, 0x40, 0x00)]
    [InlineData(0x75, 0x40, 0x38)]
    [InlineData(0x75, 0x08, 0x00)]
    [InlineData(0x00, 0x1f, 0x00)]
    public void Missile_TakesTwiceTheExperienceByteAndThirtyWithTheCarries(int experience, int health, int left)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 7).Monster(1, 6, 5, 3, (byte)health);
        world.Record[Experience] = (byte)experience;

        // Act.
        var result = Cast(world);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.MonsterHit);
        world.State.Monsters[2, 1].ShouldBe((byte)left);
    }

    [Theory]
    [InlineData(0x00, 0x1e)]
    [InlineData(0x00, 0x1d)]
    [InlineData(0x75, 0x07)]
    public void Missile_MoreThanTheHealth_Kills(int experience, int health)
    {
        // Arrange. With no last carry, health equal to the damage byte 0x1e is not enough.
        var world = Ready(new DungeonWorld(), 7).Monster(1, 6, 5, 3, (byte)health);
        world.Record[Experience] = (byte)experience;

        // Act.
        var result = Cast(world, 0, 0);

        // Assert.
        result.Outcome.ShouldBe(DungeonSpellOutcome.MonsterKilled);
        result.Killed.ShouldNotBeNull().Slot.ShouldBe(1);
    }

    [Theory]
    [InlineData(0x00, DungeonSpellOutcome.Teleported, 5, 7)]
    [InlineData(0x80, DungeonSpellOutcome.Failed, 5, 5)]
    public void Teleport_MovesOnlyToAnEmptyOddCell(int cell, DungeonSpellOutcome expected, int x, int y)
    {
        // Arrange.
        var world = Ready(new DungeonWorld(), 8).Cell(5, 7, (byte)cell);

        // Act.
        var result = Cast(world, 0x04, 0x06);

        // Assert.
        result.Outcome.ShouldBe(expected);
        (world.State.X, world.State.Y).ShouldBe(((byte)x, (byte)y));
    }
}
