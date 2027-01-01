namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class ConstructorTests : GameSessionTestsBase
{
    [Fact]
    public void Constructor_GivenANewSession_ShouldShowTheFirstIntroPage()
    {
        // Act.
        var session = NewSession();

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        InkIn(session, 16, 10).ShouldBeTrue();
        InkIn(session, 0, 0).ShouldBeFalse();
    }
}
