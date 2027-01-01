namespace WorldDomination.Ultima.Two.DomainTests.Boot.GameSpeedTests;

public sealed class FasterTests
{
    [Fact]
    public void Faster_GivenTheSpeedIsAtTheCeiling_ShouldStepDownAndRebuild()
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
    public void Faster_GivenTheStepWouldGoBelowTheFloor_ShouldChangeNothing()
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
    public void Faster_GivenTheSpeedIsAtTheResetValue_ShouldBeRefusedInsteadOfWrappingToACrash()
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
}
