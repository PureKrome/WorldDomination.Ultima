namespace WorldDomination.Ultima.Two.DomainTests.Boot.GameSpeedTests;

public sealed class RebuildTests
{
    [Fact]
    public void Rebuild_GivenASpeedBelowTheFloor_ShouldGiveAnAllZeroTable()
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
    public void Rebuild_GivenTheSlowestAllowedSpeed_ShouldScaleTheBaseWordsByTheOverage()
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

    [Theory]
    [InlineData(0x3ada)]
    [InlineData(0x3b00)]
    [InlineData(0xfeff)]
    [InlineData(0xffff)]
    public void Rebuild_GivenASpeedFrom0x3adaUp_ShouldClampToTheLastSafeValueSoTheDivideNeverOverflows(int value)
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
    public void Rebuild_GivenASpeedBetweenTheCeilingAndTheSafeLimit_ShouldLeaveItAlone(int value)
    {
        // Arrange.
        var speed = new GameSpeed { Value = (ushort)value };

        // Act.
        speed.Rebuild();

        // Assert.
        speed.Value.ShouldBe((ushort)value);
    }
}
