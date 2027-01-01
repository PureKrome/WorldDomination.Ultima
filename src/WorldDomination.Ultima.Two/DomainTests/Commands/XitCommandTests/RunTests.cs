namespace WorldDomination.Ultima.Two.DomainTests.Commands.XitCommandTests;

public sealed class RunTests
{
    [Theory]
    [InlineData(0x22, 4, 0x44)]
    [InlineData(0x24, 0, 0x48)]
    [InlineData(0x24, 4, 0x48)]
    [InlineData(0x28, 4, 0x50)]
    public void Run_GivenAVehicleOnAllowedTerrain_ShouldLeaveItOnTheCell(int avatar, int terrain, int tile)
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
    public void Run_GivenOtherTerrain_ShouldBeNotHere(int avatar, int terrain)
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
    public void Run_GivenTheAvatarIsOnFoot_ShouldSayWhat()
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
