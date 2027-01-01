namespace WorldDomination.Ultima.Two.DomainTests.Commands.ReadyWeaponCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenAnOwnedWeapon_ShouldReadyIt()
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
    public void Run_GivenHands_ShouldNeedNoCount()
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
    public void Run_GivenAWeaponNotOwned_ShouldBeepAndKeepTheWeapon()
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
    public void Run_GivenAgilityAtTheBoundary_ShouldCompareItAsAPlainByte(byte agility, bool ready)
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
    public void Run_GivenTheQuickSword_ShouldBeWeaponNine()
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
    public void Run_GivenADigitOutsideZeroToNine_ShouldThrow()
    {
        // Arrange.
        var world = new CommandWorld();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => ReadyWeaponCommand.Run(world.State, 10));
    }
}
