using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Dungeon;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class IgniteAndXitTests
{
    private const int Torches = 0x2e;

    [Fact]
    public void Ignite_InADungeonWithATorch_UsesOneAndLightsIt()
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
    public void Ignite_WithoutATorch_Beeps()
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
    public void Ignite_OnTheWorldMap_OnlyPrintsItsName()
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

    [Theory]
    [InlineData(0x22, 4, 0x44)]
    [InlineData(0x24, 0, 0x48)]
    [InlineData(0x24, 4, 0x48)]
    [InlineData(0x28, 4, 0x50)]
    public void Xit_FromAVehicleOnAllowedTerrain_LeavesItOnTheCell(int avatar, int terrain, int tile)
    {
        // Arrange.
        var world = new CommandWorld().Terrain((byte)terrain);
        world.State.AvatarTile = (byte)avatar;
        world.Record[PlayerOffsets.Class] = 2;

        // Act.
        var result = XitCommand.Run(world.State);

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        world.State.Map.TileAt(world.State.X, world.State.Y).ShouldBe((byte)tile);
        world.State.AvatarTile.ShouldBe((byte)0x7c);
    }

    [Theory]
    [InlineData(0x22, 0)]
    [InlineData(0x26, 2)]
    public void Xit_OnOtherTerrain_IsNotHere(int avatar, int terrain)
    {
        // Arrange.
        var world = new CommandWorld().Terrain((byte)terrain);
        world.State.AvatarTile = (byte)avatar;

        // Act.
        var result = XitCommand.Run(world.State);

        // Assert.
        result.Text.ShouldBe("X-IT-NOT HERE!");
        world.State.AvatarTile.ShouldBe((byte)avatar);
    }

    [Fact]
    public void Xit_OnFoot_SaysWhat()
    {
        // Arrange.
        var world = new CommandWorld();

        // Act.
        var result = XitCommand.Run(world.State);

        // Assert.
        result.Text.ShouldBe("X-IT WHAT?");
        result.End.ShouldBe(CommandEnd.Beeped);
    }
}
