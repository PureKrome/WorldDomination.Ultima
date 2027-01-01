using static WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLevelsTests.DungeonLevelsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLevelsTests;

public sealed class KlimbTests
{
    [Theory]
    [InlineData(5, 2)]
    [InlineData(4, 4)]
    public void Klimb_GivenALadderUp_ShouldGoBackInADungeonAndHigherInATower(int map, int expected)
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
    public void Klimb_GivenTheWorldMapIsMissing_ShouldFaultAndStayInside()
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

    [Fact]
    public void Klimb_GivenNoLadderUp_ShouldNotBeep()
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
    public void Klimb_GivenTheWorldMap_ShouldSayWhat()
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
