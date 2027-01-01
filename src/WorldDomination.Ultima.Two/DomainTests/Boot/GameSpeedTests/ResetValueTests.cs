namespace WorldDomination.Ultima.Two.DomainTests.Boot.GameSpeedTests;

public sealed class ResetValueTests
{
    [Fact]
    public void ResetValue_GivenTheSpeedConstants_ShouldBeTheDataImageValues()
    {
        // Arrange and act and assert.
        GameSpeed.ResetValue.ShouldBe((ushort)0xff);
        GameSpeed.Floor.ShouldBe((ushort)0x068a);
        GameSpeed.Step.ShouldBe((ushort)0x200);
        GameSpeed.Ceiling.ShouldBe((ushort)0x3a00);
        GameSpeed.TableLength.ShouldBe(20);
    }
}
