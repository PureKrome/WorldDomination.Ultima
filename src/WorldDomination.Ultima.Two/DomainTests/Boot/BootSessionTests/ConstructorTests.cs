namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

public sealed class ConstructorTests : BootSessionTestsBase
{
    [Fact]
    public void Constructor_GivenAStart_ShouldShowTheFirstIntroPageAndResetTheSpeed()
    {
        // Arrange and act.
        var session = NewSession();

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        session.Mode.ShouldBe(DisplayMode.Text);
        session.DemoFlag.ShouldBeFalse();
        session.Speed.Value.ShouldBe(GameSpeed.ResetValue);
        session.Screen.RowText(10).Substring(16, 6).ShouldBe("ORIGIN");
        session.Screen.RowText(12).Substring(11, 16).ShouldBe("PROUDLY PRESENTS");
        session.DelayIndex.ShouldBe(0x0a);
    }

    [Fact]
    public void Constructor_GivenNullArguments_ShouldThrow()
    {
        // Arrange and act.
        var file = Record.Exception(() => new BootSession(null!, new GameSpeed()));
        var speed = Record.Exception(() => new BootSession(_file, null!));

        // Assert.
        file.ShouldBeOfType<ArgumentNullException>();
        speed.ShouldBeOfType<ArgumentNullException>();
    }
}
