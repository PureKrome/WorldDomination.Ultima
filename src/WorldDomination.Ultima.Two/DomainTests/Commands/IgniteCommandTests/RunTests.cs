using static WorldDomination.Ultima.Two.DomainTests.Commands.IgniteCommandTests.IgniteAndXitFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.IgniteCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenADungeonWithATorch_ShouldUseOneAndLightIt()
    {
        // Arrange.
        var world = new DungeonWorld();
        world.Record[Torches] = 0x10;

        // Act.
        var result = IgniteCommand.Run(world.State);

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        world.Record[Torches].ShouldBe((byte)0x09);
        world.State.StepToggle.ShouldBe((byte)0x96);
    }

    [Fact]
    public void Run_GivenNoTorch_ShouldBeep()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        var result = IgniteCommand.Run(world.State);

        // Assert.
        result.Text.ShouldBe("IGNITE TORCH\nNONE OWNED!");
        result.End.ShouldBe(CommandEnd.Beeped);
        world.State.StepToggle.ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenTheWorldMap_ShouldOnlyPrintItsName()
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[Torches] = 0x02;

        // Act.
        var result = IgniteCommand.Run(world.State);

        // Assert.
        result.Text.ShouldBe("IGNITE TORCH");
        world.Record[Torches].ShouldBe((byte)0x02);
    }
}
