using WorldDomination.Ultima.Two.Domain.Commands;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class ViewTests
{
    [Fact]
    public void Run_WithAHelm_UsesOneAndShowsTheMap()
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0xa5] = 0x10;

        // Act.
        var result = ViewCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new ViewResult("VIEW\nWITH MAGICAL HELM!", CommandEnd.Completed, Viewed: true));
        world.Record[0xa5].ShouldBe((byte)0x09);
    }

    [Fact]
    public void Run_WithoutAHelm_AnswersWhat()
    {
        // Arrange.
        var world = new CommandWorld();

        // Act.
        var result = ViewCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new ViewResult("VIEW WHAT?", CommandEnd.Completed, Viewed: false));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Run_InATowerOrDungeon_AnswersWhatAndKeepsTheHelm(byte map)
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0xa5] = 0x02;
        world.State.MapNumber = map;

        // Act.
        var result = ViewCommand.Run(world.State);

        // Assert.
        result.Viewed.ShouldBeFalse();
        world.Record[0xa5].ShouldBe((byte)0x02);
    }

    [Fact]
    public void Run_TheLastHelm_LeavesZero()
    {
        // Arrange.
        var world = new CommandWorld(map: 2);
        world.Record[0xa5] = 0x01;

        // Act.
        ViewCommand.Run(world.State);

        // Assert.
        world.Record[0xa5].ShouldBe((byte)0x00);
    }
}
