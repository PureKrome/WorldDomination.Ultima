namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class DisplayTests : GameSessionTestsBase
{
    [Fact]
    public void Display_GivenTheChoicesOrNone_ShouldBeTheGivenChoicesOrTheDefaultLook()
    {
        NewSession().Display.ShouldBe(new DisplaySettings());
        _display = new DisplaySettings { WindowScale = 2, Fullscreen = true };

        NewSession().Display.ShouldBe(_display);
        GameSession.Unavailable(["X"], _display).Display.ShouldBe(_display);
        GameSession.Unavailable(["X"]).Display.ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void Display_GivenAChoiceOnTheSettingsScreen_ShouldSaveItShowItAtOnceAndKeepItWhenTheScreenCloses()
    {
        // Arrange: the window size is the first display row.
        var session = NewSession();
        session.ToggleSettings();
        MoveTo(session, FirstDisplayRow);

        // Act.
        session.Press(BiosKeys.Enter);

        // Assert: the new size is in force while the screen is still open, was saved, and stays after it closes.
        session.Display.WindowScale.ShouldBe(4);
        _savedDisplays.ShouldBe([new DisplaySettings { WindowScale = 4 }]);
        session.ToggleSettings();
        session.Display.WindowScale.ShouldBe(4);
    }

    [Fact]
    public void Display_GivenAChoiceThatCannotBeSaved_ShouldNotApplyIt()
    {
        // Arrange.
        _displayProblem = "DISK FULL";
        var session = NewSession();
        session.ToggleSettings();
        MoveTo(session, FirstDisplayRow + 1);

        // Act.
        session.Press(BiosKeys.Enter);

        // Assert.
        session.Display.Fullscreen.ShouldBeFalse();
        _savedDisplays.ShouldBeEmpty();
    }
}
