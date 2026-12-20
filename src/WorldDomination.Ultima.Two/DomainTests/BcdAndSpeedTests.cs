using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Creation;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class BcdAndSpeedTests
{
    [Theory]
    [InlineData(0x15, 0x05, 0x20)]
    [InlineData(0x09, 0x01, 0x10)]
    [InlineData(0x95, 0x10, 0x05)]
    [InlineData(0x99, 0x01, 0x00)]
    [InlineData(0x90, 0x15, 0x05)]
    [InlineData(0x00, 0x00, 0x00)]
    public void Add_PackedBcd_AppliesDaaAndDropsTheCarry(int a, int b, int expected)
    {
        // Arrange and act.
        byte sum = Bcd.Add((byte)a, (byte)b);

        // Assert.
        sum.ShouldBe((byte)expected);
    }

    [Theory]
    [InlineData(0x90, 0x20, 0x70, false)]
    [InlineData(0x30, 0x15, 0x15, false)]
    [InlineData(0x20, 0x20, 0x00, false)]
    [InlineData(0x15, 0x20, 0x95, true)]
    [InlineData(0x10, 0x19, 0x91, true)]
    [InlineData(0x00, 0x10, 0x90, true)]
    public void Subtract_PackedBcd_AppliesDasAndReportsTheBorrow(int a, int b, int expected, bool borrow)
    {
        // Arrange and act.
        byte difference = Bcd.Subtract((byte)a, (byte)b, out bool borrowed);

        // Assert.
        difference.ShouldBe((byte)expected);
        borrowed.ShouldBe(borrow);
    }

    [Fact]
    public void Constants_Speed_AreTheDataImageValues()
    {
        // Arrange and act and assert.
        GameSpeed.ResetValue.ShouldBe((ushort)0xff);
        GameSpeed.Floor.ShouldBe((ushort)0x068a);
        GameSpeed.Step.ShouldBe((ushort)0x200);
        GameSpeed.Ceiling.ShouldBe((ushort)0x3a00);
        GameSpeed.TableLength.ShouldBe(20);
    }

    [Fact]
    public void Rebuild_SpeedBelowTheFloor_GivesAnAllZeroTable()
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();

        // Act.
        speed.Rebuild();

        // Assert.
        speed.Value.ShouldBe((ushort)0xff);
        for (int index = 0; index < GameSpeed.TableLength * 2; index += 2)
        {
            speed.DelayRounds(index).ShouldBe(0);
        }

    }

    [Fact]
    public void Rebuild_SlowestAllowedSpeed_ScalesTheBaseWordsByTheOverage()
    {
        // Arrange.
        var speed = new GameSpeed { Value = GameSpeed.Ceiling };

        // Act.
        speed.Rebuild();

        // Assert.
        speed.DelayRounds(0).ShouldBe(47);
        speed.DelayRounds(4).ShouldBe(64469);
        speed.DelayRounds(8).ShouldBe(23);
        speed.DelayRounds(0x0a).ShouldBe(23);
        speed.DelayRounds(0x26).ShouldBe(0);
    }

    [Fact]
    public void Faster_AtTheCeiling_StepsDownAndRebuilds()
    {
        // Arrange.
        var speed = new GameSpeed { Value = GameSpeed.Ceiling };

        // Act.
        bool changed = speed.Faster();

        // Assert.
        changed.ShouldBeTrue();
        speed.Value.ShouldBe((ushort)0x3800);
        speed.DelayRounds(0x0a).ShouldBeLessThan(23);
    }

    [Fact]
    public void Faster_WouldGoBelowTheFloor_ChangesNothing()
    {
        // Arrange.
        var speed = new GameSpeed { Value = 0x0800 };

        // Act.
        bool changed = speed.Faster();

        // Assert.
        changed.ShouldBeFalse();
        speed.Value.ShouldBe((ushort)0x0800);
    }

    [Fact]
    public void Faster_AtTheResetValue_IsRefusedInsteadOfWrappingToACrash()
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();

        // Act.
        bool changed = speed.Faster();

        // Assert.
        changed.ShouldBeFalse();
        speed.Value.ShouldBe(GameSpeed.ResetValue);
    }

    [Theory]
    [InlineData(0x3ada)]
    [InlineData(0x3b00)]
    [InlineData(0xfeff)]
    [InlineData(0xffff)]
    public void Rebuild_SpeedFrom0x3adaUp_ClampsToTheLastSafeValueSoTheDivideNeverOverflows(int value)
    {
        // Arrange.
        var speed = new GameSpeed { Value = (ushort)value };

        // Act.
        speed.Rebuild();

        // Assert.
        speed.Value.ShouldBe(GameSpeed.SafeLimit);
        speed.DelayRounds(4).ShouldBe(65531);
    }

    [Theory]
    [InlineData(0x3a01)]
    [InlineData(0x3ad9)]
    public void Rebuild_SpeedBetweenTheCeilingAndTheSafeLimit_IsLeftAlone(int value)
    {
        // Arrange.
        var speed = new GameSpeed { Value = (ushort)value };

        // Act.
        speed.Rebuild();

        // Assert.
        speed.Value.ShouldBe((ushort)value);
    }

    [Fact]
    public void Slower_FromAWrappedHighValue_IsRefused()
    {
        // Arrange.
        var speed = new GameSpeed { Value = 0xfeff };

        // Act.
        bool changed = speed.Slower();

        // Assert.
        changed.ShouldBeFalse();
        speed.Value.ShouldBe((ushort)0xfeff);
    }

    [Fact]
    public void Slower_StepsUpAndStopsAtTheCeiling()
    {
        // Arrange.
        var speed = new GameSpeed { Value = 0x3800 };

        // Act.
        bool first = speed.Slower();
        bool second = speed.Slower();

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        speed.Value.ShouldBe(GameSpeed.Ceiling);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(1)]
    [InlineData(0x28)]
    public void DelayRounds_BadIndex_Throws(int index)
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        var error = Record.Exception(() => speed.DelayRounds(index));

        // Assert.
        error.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
