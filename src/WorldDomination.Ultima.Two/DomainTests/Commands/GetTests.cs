using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class GetTests
{
    private const byte ArmourTerrain = 0x2a;
    private const byte WeaponTerrain = 0x2c;

    [Fact]
    public void Run_OnWeaponTerrain_TakesAWeaponAndClearsTheCell()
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
    public void Run_OnArmourTerrain_TakesArmourOneToThree()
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
    public void Run_ARollOfZero_IsEmptyButStillClearsTheCell(byte terrain, byte roll, string name)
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
    public void Run_OnOtherTerrain_AnswersWhat()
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
    public void Run_AFullCount_WrapsUnlessFixed()
    {
        // Arrange.
        var faithful = new CommandWorld().Terrain(WeaponTerrain);
        faithful.Record[0x40 + 1] = 0x99;
        var fixedUp = new CommandWorld().Terrain(WeaponTerrain);
        fixedUp.Record[0x40 + 1] = 0x99;

        // Act.
        GetCommand.Run(faithful.State, new FixedRandom(0x01));
        GetCommand.Run(fixedUp.State, new FixedRandom(0x01), new OriginalBugs { FixFoundCounterWrap = true });

        // Assert.
        faithful.Record[0x40 + 1].ShouldBe((byte)0x00);
        fixedUp.Record[0x40 + 1].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Run_InAVillage_Works()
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
    public void Run_InATowerOrDungeon_IsNotPorted()
    {
        // Arrange.
        var world = new CommandWorld();
        world.State.MapNumber = 4;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => GetCommand.Run(world.State, new FixedRandom()));
    }
}
