using static WorldDomination.Ultima.Two.DomainTests.Commands.GetCommandTests.GetFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.GetCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenWeaponTerrain_ShouldTakeAWeaponAndClearTheCell()
    {
        // Arrange: the roll 0x0b (and 7 is 3) picks weapon 3.
        var world = new CommandWorld().Terrain(WeaponTerrain);

        // Act.
        var result = GetCommand.Run(world.State, new FixedRandom(0x0b));

        // Assert.
        result.ShouldBe(new CommandResult("GET WEAPON", CommandEnd.Completed));
        world.Record[0x40 + 3].ShouldBe((byte)1);
        world.State.Map.TileAt(20, 20).ShouldBe((byte)8);
    }

    [Fact]
    public void Run_GivenArmourTerrain_ShouldTakeArmourOneToThree()
    {
        // Arrange: the roll 0x07 (and 3 is 3) picks armour 3.
        var world = new CommandWorld().Terrain(ArmourTerrain);

        // Act.
        var result = GetCommand.Run(world.State, new FixedRandom(0x07));

        // Assert.
        result.ShouldBe(new CommandResult("GET ARMOUR", CommandEnd.Completed));
        world.Record[0x60 + 3].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(WeaponTerrain, 0x08, " WEAPON")]
    [InlineData(ArmourTerrain, 0x04, " ARMOUR")]
    public void Run_GivenARollOfZero_ShouldBeEmptyButStillClearTheCell(byte terrain, byte roll, string name)
    {
        // Arrange: 0x08 and 7 is 0; 0x04 and 3 is 0.
        var world = new CommandWorld().Terrain(terrain);

        // Act.
        var result = GetCommand.Run(world.State, new FixedRandom(roll));

        // Assert.
        result.Text.ShouldBe("GET" + name + " EMPTY!");
        world.State.Map.TileAt(20, 20).ShouldBe((byte)8);
        world.Record.Skip(0x40).Take(0x30).ShouldAllBe(count => count == 0);
    }

    [Fact]
    public void Run_GivenOtherTerrain_ShouldAnswerWhat()
    {
        // Arrange.
        var world = new CommandWorld().Terrain(0x08);
        var random = new FixedRandom(0x01);

        // Act.
        var result = GetCommand.Run(world.State, random);

        // Assert.
        result.ShouldBe(new CommandResult("GET WHAT?", CommandEnd.Completed));
        world.State.Map.TileAt(20, 20).ShouldBe((byte)(0x08 * 2));
        random.Calls.ShouldBe(0);
    }

    [Fact]
    public void Run_GivenAFullCount_ShouldStopAt99()
    {
        // Arrange.
        var world = new CommandWorld().Terrain(WeaponTerrain);
        world.Record[0x40 + 1] = 0x99;

        // Act.
        GetCommand.Run(world.State, new FixedRandom(0x01));

        // Assert: the original wraps to 00; the port stops at 99 (owner decision, bugs row 20).
        world.Record[0x40 + 1].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Run_GivenAVillage_ShouldWork()
    {
        // Arrange.
        var world = new CommandWorld(map: 1).Terrain(WeaponTerrain);

        // Act.
        var result = GetCommand.Run(world.State, new FixedRandom(0x01));

        // Assert.
        result.Text.ShouldBe("GET WEAPON");
        world.Record[0x40 + 1].ShouldBe((byte)1);
    }

    [Fact]
    public void Run_GivenATowerOrDungeon_ShouldNotBePorted()
    {
        // Arrange.
        var world = new CommandWorld();
        world.State.MapNumber = 4;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => GetCommand.Run(world.State, new FixedRandom()));
    }
}
