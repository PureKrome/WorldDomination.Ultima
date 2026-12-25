using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed partial class GameSessionTests
{
    private int FirstDisplayRow => SettingsScreen.Switches.Count + SettingsScreen.Extras.Count;

    private static void MoveTo(GameSession session, int row)
    {
        for (int i = 0; i < row; i++)
        {
            session.Press(BiosKeys.Down);
        }
    }

    [Fact]
    public void Display_IsTheGivenChoices_AndTheDefaultLookWithNone()
    {
        NewSession().Display.ShouldBe(new DisplaySettings());
        _display = new DisplaySettings { WindowScale = 2, Fullscreen = true };

        NewSession().Display.ShouldBe(_display);
        GameSession.Unavailable(["X"], _display).Display.ShouldBe(_display);
        GameSession.Unavailable(["X"]).Display.ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void Display_AChoiceOnTheSettingsScreen_IsSavedAndShownAtOnce_AndKeptWhenTheScreenCloses()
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
    public void Display_AChoiceThatCannotBeSaved_IsNotApplied()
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
