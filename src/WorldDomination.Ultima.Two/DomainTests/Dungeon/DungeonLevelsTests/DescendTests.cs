using static WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLevelsTests.DungeonLevelsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLevelsTests;

public sealed class DescendTests
{
    [Theory]
    [InlineData(5, 4)]
    [InlineData(4, 2)]
    public void Descend_GivenALadderDown_ShouldGoDeeperInADungeonAndLowerInATower(int map, int expected)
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

    [Fact]
    public void Descend_GivenLevelTen_ShouldPrintTwoDecimalDigits()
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
    public void Descend_GivenLevelZeroIsLeft_ShouldReturnToTheSavedWorldPositionAndWriteThePlayer(int map, bool descend)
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

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void Descend_GivenLevelFifteen_ShouldRefuseTheMove(int map, bool descend)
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
    public void Descend_GivenNoLadderDown_ShouldBeep()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, Up);

        // Act.
        var result = DungeonLevels.Descend(world.State);

        // Assert.
        result.Text.ShouldBe("DESCEND-WHAT?");
        result.End.ShouldBe(CommandEnd.Beeped);
    }
}
