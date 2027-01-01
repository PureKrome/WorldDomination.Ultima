namespace WorldDomination.Ultima.Two.DomainTests.Commands.WearArmourCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenOwnedArmour_ShouldWearIt()
    {
        // Arrange: leather (2) is owned; 2 * 8 = 16 is below strength 0x30.
        var world = new CommandWorld();
        world.Record[0x60 + 2] = 0x01;
        world.Record[0x15] = 0x30;

        // Act.
        var result = WearArmourCommand.Run(world.State, 2);

        // Assert.
        result.ShouldBe(new CommandResult(WearArmourCommand.Menu + "2\nLEATHER READY.", CommandEnd.Completed));
        world.Record[0x2c].ShouldBe((byte)2);
    }

    [Fact]
    public void Run_GivenArmourNotOwned_ShouldEndWithoutABeep()
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0x15] = 0x99;

        // Act.
        var result = WearArmourCommand.Run(world.State, 4);

        // Assert: unlike R, W jumps to 0a33 here.
        result.ShouldBe(new CommandResult(WearArmourCommand.Menu + "4\nPLATE NOT OWNED!", CommandEnd.Completed));
        world.Record[0x2c].ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenTooLittleStrength_ShouldKeepTheArmour()
    {
        // Arrange: 6 * 8 = 48 is not below strength 0x30.
        var world = new CommandWorld();
        world.Record[0x60 + 6] = 0x01;
        world.Record[0x15] = 0x30;
        world.Record[0x2c] = 0x01;

        // Act.
        var result = WearArmourCommand.Run(world.State, 6);

        // Assert.
        result.Text.ShouldEndWith("6\nPOWER <-THOU ART NOT\nSTRONG ENOUGH TO WEAR!");
        result.End.ShouldBe(CommandEnd.Completed);
        world.Record[0x2c].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(9)]
    public void Run_GivenADigitOfSevenOrMore_ShouldTakeTheArmourOff(int digit)
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0x15] = 0x10;
        world.Record[0x2c] = 0x03;

        // Act.
        var result = WearArmourCommand.Run(world.State, digit);

        // Assert.
        result.Text.ShouldEndWith($"{digit}\nSKIN READY.");
        world.Record[0x2c].ShouldBe((byte)0);
    }
}
