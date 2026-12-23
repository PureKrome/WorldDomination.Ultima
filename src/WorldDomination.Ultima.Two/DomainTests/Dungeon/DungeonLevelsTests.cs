using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

public sealed class DungeonLevelsTests
{
    private const byte Down = 0x20;
    private const byte Up = 0x10;

    [Theory]
    [InlineData(5, 4)]
    [InlineData(4, 2)]
    public void Descend_OnALadderDown_GoesDeeperInADungeonAndLowerInATower(int map, int expected)
    {
        // Arrange.
        var world = new DungeonWorld(level: 3, map: (byte)map).Cell(5, 5, Down);

        // Act.
        var result = DungeonLevels.Descend(world.State);

        // Assert.
        result.Outcome.ShouldBe(LevelChangeOutcome.Changed);
        result.Text.ShouldBe($"DESCEND\nTO LEVEL 0{expected}");
        world.State.DungeonLevel.ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(4, 4)]
    public void Klimb_OnALadderUp_GoesBackInADungeonAndHigherInATower(int map, int expected)
    {
        // Arrange.
        var world = new DungeonWorld(level: 3, map: (byte)map).Cell(5, 5, Up);

        // Act.
        var result = DungeonLevels.Klimb(world.State);

        // Assert.
        result.Text.ShouldBe($"KLIMB\nTO LEVEL 0{expected}");
        world.State.DungeonLevel.ShouldBe((byte)expected);
    }

    [Fact]
    public void Descend_ToLevelTen_PrintsTwoDecimalDigits()
    {
        // Arrange.
        var world = new DungeonWorld(level: 9).Cell(5, 5, Down);

        // Act.
        var result = DungeonLevels.Descend(world.State);

        // Assert.
        result.Text.ShouldBe("DESCEND\nTO LEVEL 10");
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(4, true)]
    public void LeavingThroughLevelZero_ReturnsToTheSavedWorldPositionAndWritesThePlayer(int map, bool descend)
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, (byte)map, fill: 0);
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(2, (byte)map, 7, 8);
        state.X = 5;
        state.Y = 5;
        DungeonState.Cells(state).SetCell(0, 5, 5, descend ? Down : Up);

        // Act.
        var result = descend ? DungeonLevels.Descend(state) : DungeonLevels.Klimb(state);

        // Assert.
        result.Outcome.ShouldBe(LevelChangeOutcome.Left);
        state.MapNumber.ShouldBe((byte)0);
        (state.X, state.Y).ShouldBe(((byte)7, (byte)8));
        fixture.Store.ReadHead("PLAYER", 0x100).ShouldNotBeNull()[PlayerOffsets.Map].ShouldBe((byte)0);
    }

    [Fact]
    public void Leaving_WithTheWorldMapMissing_FaultsAndStaysInside()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, Up);

        // Act.
        var result = DungeonLevels.Klimb(world.State);

        // Assert.
        result.Outcome.ShouldBe(LevelChangeOutcome.Faulted);
        result.Fault.ShouldNotBeNull();
        world.State.MapNumber.ShouldBe((byte)5);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void PastLevelFifteen_IsRefused(int map, bool descend)
    {
        // Arrange.
        var world = new DungeonWorld(level: 15, map: (byte)map).Cell(5, 5, descend ? Down : Up);

        // Act.
        var result = descend ? DungeonLevels.Descend(world.State) : DungeonLevels.Klimb(world.State);

        // Assert.
        result.Outcome.ShouldBe(LevelChangeOutcome.Refused);
        world.State.DungeonLevel.ShouldBe((byte)15);
    }

    [Fact]
    public void Descend_WithoutALadderDown_Beeps()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, Up);

        // Act.
        var result = DungeonLevels.Descend(world.State);

        // Assert.
        result.Text.ShouldBe("DESCEND-WHAT?");
        result.End.ShouldBe(CommandEnd.Beeped);
    }

    [Fact]
    public void Klimb_WithoutALadderUp_DoesNotBeep()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, Down);

        // Act.
        var result = DungeonLevels.Klimb(world.State);

        // Assert.
        result.Text.ShouldBe("KLIMB-WHAT?");
        result.End.ShouldBe(CommandEnd.Completed);
    }

    [Fact]
    public void Klimb_OnTheWorldMap_SaysWhat()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var result = DungeonLevels.Klimb(state);

        // Assert.
        result.Outcome.ShouldBe(LevelChangeOutcome.NoLadder);
    }
}
