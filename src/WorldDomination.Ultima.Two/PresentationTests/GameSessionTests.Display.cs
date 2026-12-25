using WorldDomination.Ultima.Two.Domain.Display;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The window options on the settings screen: kept at once and announced to the window so that it can apply them live (#292).</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Display_WithNoSettings_IsTheDefault()
    {
        // Arrange and act.
        var session = StartedWorld();

        // Assert.
        session.Display.ShouldBe(new GameDisplay());
    }

    [Fact]
    public void ToggleSettings_AWindowOptionChanged_IsSavedAndTheWindowIsToldAtOnce()
    {
        // Arrange: the window size is the fourth to last row.
        var session = StartedWorld();
        int raised = 0;
        session.DisplayChanged += (_, _) => raised++;
        session.ToggleSettings();
        for (int i = 0; i < 4; i++)
        {
            session.Press(BiosKeys.Up);
        }

        // Act.
        session.Press(BiosKeys.Enter);

        // Assert: the screen is still open, and the new size is already in force.
        _savedDisplay.ShouldBe([new GameDisplay { WindowSize = "4x" }]);
        session.Display.WindowSize.ShouldBe("4x");
        raised.ShouldBe(1);
    }

    [Fact]
    public void ToggleSettings_AnExtraChanged_DoesNotTellTheWindow()
    {
        // Arrange.
        var session = StartedWorld();
        int raised = 0;
        session.DisplayChanged += (_, _) => raised++;
        session.ToggleSettings();
        for (int i = 0; i < 8; i++)
        {
            session.Press(BiosKeys.Up);
        }

        // Act.
        session.Press(BiosKeys.Enter);

        // Assert.
        raised.ShouldBe(0);
        _savedDisplay.ShouldBeEmpty();
    }

    [Fact]
    public void ToggleSettings_OpenedAgain_ShowsTheChosenWindowOptions()
    {
        // Arrange: set the pixel shape, close and reopen.
        _startDisplay = new GameDisplay { Scaling = "integer" };
        var session = StartedWorld();
        session.ToggleSettings();
        session.Press(BiosKeys.Up);
        session.Press(BiosKeys.Enter);
        session.Press(BiosKeys.Escape);

        // Act.
        session.ToggleSettings();
        session.Press(BiosKeys.Up);

        // Assert.
        session.Display.ShouldBe(new GameDisplay { Scaling = "integer", Aspect = "square" });
    }
}
