using WorldDomination.Ultima.Two.Domain.Commands;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class ReadyAndWearTests
{
    [Fact]
    public void ReadyWeapon_Owned_ReadiesIt()
    {
        // Arrange: weapon 3 (AXE) is owned; 3 * 8 = 24 is below agility 0x30.
        var world = new CommandWorld();
        world.Record[0x40 + 3] = 0x01;
        world.Record[0x16] = 0x30;

        // Act.
        var result = ReadyWeaponCommand.Run(world.State, 3);

        // Assert.
        result.ShouldBe(new CommandResult(ReadyWeaponCommand.Menu + "3\nAXE READY.", CommandEnd.Completed));
        world.Record[0x2b].ShouldBe((byte)3);
    }

    [Fact]
    public void ReadyWeapon_Hands_NeedNoCount()
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0x2b] = 0x05;
        world.Record[0x16] = 0x10;

        // Act.
        var result = ReadyWeaponCommand.Run(world.State, 0);

        // Assert.
        result.Text.ShouldEndWith("0\nHANDS READY.");
        world.Record[0x2b].ShouldBe((byte)0);
    }

    [Fact]
    public void ReadyWeapon_NotOwned_BeepsAndKeepsTheWeapon()
    {
        // Arrange.
        var world = new CommandWorld();
        world.Record[0x16] = 0x99;
        world.Record[0x2b] = 0x02;

        // Act.
        var result = ReadyWeaponCommand.Run(world.State, 5);

        // Assert.
        result.ShouldBe(new CommandResult(ReadyWeaponCommand.Menu + "5\nSWORD NOT OWNED!", CommandEnd.Beeped));
        world.Record[0x2b].ShouldBe((byte)2);
    }

    [Theory]
    [InlineData((byte)0x18, false)]
    [InlineData((byte)0x19, true)]
    public void ReadyWeapon_AgilityIsComparedAsAPlainByte(byte agility, bool ready)
    {
        // Arrange: 3 * 8 = 24 = 0x18 must be below the plain agility byte (0x19 is decimal 19 as BCD, but 25 as a byte).
        var world = new CommandWorld();
        world.Record[0x40 + 3] = 0x01;
        world.Record[0x16] = agility;

        // Act.
        var result = ReadyWeaponCommand.Run(world.State, 3);

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        result.Text.EndsWith(" READY.", StringComparison.Ordinal).ShouldBe(ready);
        world.Record[0x2b].ShouldBe(ready ? (byte)3 : (byte)0);
        if (!ready)
        {
            result.Text.ShouldEndWith(" <-THOU ART NOT \nAGILE ENOUGH TO WIELD!");
        }
    }

    [Fact]
    public void ReadyWeapon_TheQuickSword_IsWeaponNine()
    {
        // Arrange: 9 * 8 = 72 is below agility 0x99 (153).
        var world = new CommandWorld();
        world.Record[0x40 + 9] = 0x01;
        world.Record[0x16] = 0x99;

        // Act.
        var result = ReadyWeaponCommand.Run(world.State, 9);

        // Assert.
        result.Text.ShouldEndWith("9\nQUICK SWORD READY.");
        world.Record[0x2b].ShouldBe((byte)9);
    }

    [Fact]
    public void ReadyWeapon_ADigitOutsideZeroToNine_Throws()
    {
        // Arrange.
        var world = new CommandWorld();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => ReadyWeaponCommand.Run(world.State, 10));
    }

    [Fact]
    public void WearArmour_Owned_WearsIt()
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
    public void WearArmour_NotOwned_EndsWithoutABeep()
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
    public void WearArmour_TooWeak_KeepsTheArmour()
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
    public void WearArmour_ADigitOfSevenOrMore_TakesTheArmourOff(int digit)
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
