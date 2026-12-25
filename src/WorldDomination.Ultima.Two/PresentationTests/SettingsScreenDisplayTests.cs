using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Display;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The window option rows of the settings screen (#292): window size, full screen, scaling and pixel shape, after the extras.</summary>
public sealed class SettingsScreenDisplayTests
{
    private readonly List<GameDisplay> _saved = [];
    private string? _problem;

    [Fact]
    public void Options_AreTheFourWindowSettingsInOrder() =>
        SettingsScreen.Options.Select(row => row.Title).ShouldBe(["WINDOW SIZE", "FULL SCREEN", "SCALING", "PIXEL SHAPE"]);

    [Fact]
    public void Options_AreTheDefaultsByDefault() =>
        SettingsScreen.Options.Select(row => row.Get(new GameDisplay())).ShouldBe(["3x", "OFF", "fit", "4:3"]);

    [Fact]
    public void Screen_WithTheOptions_NeedsFourPagesOfFive() =>
        Open().PageCount.ShouldBe(4);

    [Fact]
    public void Press_EnterOnTheWindowSize_CyclesThroughTheSizesAndKeepsEachAtOnce()
    {
        // Arrange: Up four times from the first row is the window size.
        var screen = Open();
        for (int i = 0; i < 4; i++)
        {
            screen.Press(BiosKeys.Up);
        }

        // Act: 3x to 4x to 2x to 3x.
        screen.Press(BiosKeys.Enter);
        screen.Press(BiosKeys.Character(' '));
        screen.Press(BiosKeys.Enter);

        // Assert.
        _saved.Select(display => display.WindowSize).ShouldBe(["4x", "2x", "3x"]);
        screen.Display.WindowSize.ShouldBe("3x");
        screen.Bugs.ShouldBe(OriginalBugs.Faithful);
        screen.Enhancements.ShouldBe(GameEnhancements.None);
    }

    [Fact]
    public void Press_EnterOnFullScreen_FlipsTheSwitchAndDrawsTheBox()
    {
        // Arrange.
        var screen = OpenOn(3);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Display.Fullscreen.ShouldBeTrue();
        Rows(screen).ShouldContain(row => row.Contains("> [X] FULL SCREEN", StringComparison.Ordinal));
        Rows(screen).ShouldContain(row => row.Contains("BORDERLESS, AT THE DESKTOP SIZE", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_EnterOnScaling_TogglesBetweenFitAndInteger()
    {
        // Arrange.
        var screen = OpenOn(2);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Display.Scaling.ShouldBe("integer");
        Rows(screen).ShouldContain(row => row.Contains(">     SCALING: INTEGER", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_EnterOnPixelShape_TogglesBetweenFourByThreeAndSquare()
    {
        // Arrange: the last row.
        var screen = OpenOn(1);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Display.Aspect.ShouldBe("square");
        Rows(screen).ShouldContain(row => row.Contains(">     PIXEL SHAPE: SQUARE", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_EnterOnAChoiceWhenSavingFails_KeepsTheOldChoiceAndShowsWhy()
    {
        // Arrange.
        _problem = "DISK FULL";
        var screen = OpenOn(1);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Display.ShouldBe(new GameDisplay());
        screen.Screen.RowText(23).ShouldContain("DISK FULL");
    }

    [Fact]
    public void Screen_ChoiceRows_FitTheScreen()
    {
        // Arrange: the last page, with every option changed to its longest value.
        var screen = Open(new GameDisplay { Scaling = "integer", Aspect = "square", Fullscreen = true });
        screen.Press(BiosKeys.PageUp);

        // Act.
        var rows = Rows(screen);

        // Assert.
        rows.ShouldContain(row => row.Contains("PAGE 4/4", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("SCALING: INTEGER", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("PIXEL SHAPE: SQUARE", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("[X] FULL SCREEN", StringComparison.Ordinal));
        rows.ShouldAllBe(row => row.Length == 40);
    }

    private static List<string> Rows(SettingsScreen screen) => Enumerable.Range(0, 25).Select(screen.Screen.RowText).ToList();

    private SettingsScreen Open(GameDisplay? display = null) => new(
        OriginalBugs.Faithful,
        _ => null,
        GameEnhancements.None,
        _ => null,
        display ?? new GameDisplay(),
        changed =>
        {
            if (_problem is null)
            {
                _saved.Add(changed);
            }

            return _problem;
        });

    // Opens with the highlight on the option that is this many rows from the end (1 is the pixel shape).
    private SettingsScreen OpenOn(int fromEnd)
    {
        var screen = Open();
        for (int i = 0; i < fromEnd; i++)
        {
            screen.Press(BiosKeys.Up);
        }

        return screen;
    }
}
