using static WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests.GameSessionTestsBase;

namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class UnavailableTests
{
    [Fact]
    public void Unavailable_GivenTheUnavailableScreen_ShouldShowTheLinesAndAskToExitOnAnyKey()
    {
        // Arrange.
        var session = GameSession.Unavailable(["ULTIMA II CANNOT START", "MISSING: PLAYER"]);

        // Act.
        bool before = session.ExitRequested;
        session.Advance(Frame);
        session.Press(BiosKeys.Character('x'));

        // Assert.
        before.ShouldBeFalse();
        session.ExitRequested.ShouldBeTrue();
        InkIn(session, 0, 0).ShouldBeTrue();
    }

    [Fact]
    public void Unavailable_GivenTheSettingsKey_ShouldDoNothing()
    {
        // Arrange.
        var session = GameSession.Unavailable(["X"]);

        // Act.
        session.ToggleSettings();

        // Assert.
        session.SettingsOpen.ShouldBeFalse();
    }
}
