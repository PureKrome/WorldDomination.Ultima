using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class SettingsScreenDisplayTests
{
    private readonly List<DisplaySettings> _saved = [];
    private string? _problem;

    [Fact]
    public void DisplayRows_AreTheFourChoicesOfUltimaI_AndEveryRowReachesEveryValue()
    {
        // Assert: window size, full screen, scaling, pixel shape.
        SettingsScreen.DisplayRows.Select(row => row.Title).ShouldBe(["WINDOW SIZE", "FULL SCREEN", "SCALING", "PIXEL SHAPE"]);
        SettingsScreen.DisplayRows.ShouldAllBe(row => row.Title.Length + row.Description.Length > 0 && row.Description.Length <= 34);
    }

    [Fact]
    public void WindowSize_CyclesThroughTheThreeSizes_AndWraps()
    {
        // Arrange.
        var row = SettingsScreen.DisplayRows[0];
        var display = new DisplaySettings();

        // Act and assert: 960 x 720 (the default), then 1280 x 960, then back to 640 x 480 and 960 x 720.
        row.Value(display).ShouldBe("960 X 720");
        display = row.Next(display);
        row.Value(display).ShouldBe("1280 X 960");
        display = row.Next(display);
        row.Value(display).ShouldBe("640 X 480");
        row.Next(display).ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void TheOtherRows_FlipTheirOwnChoiceOnly()
    {
        var faithful = new DisplaySettings();

        SettingsScreen.DisplayRows[1].Next(faithful).ShouldBe(faithful with { Fullscreen = true });
        SettingsScreen.DisplayRows[2].Next(faithful).ShouldBe(faithful with { IntegerScaling = true });
        SettingsScreen.DisplayRows[3].Next(faithful).ShouldBe(faithful with { SquarePixels = true });
        SettingsScreen.DisplayRows.Select(row => row.Value(faithful)).ShouldBe(["960 X 720", "OFF", "FIT WINDOW", "4:3 (DOS)"]);
        SettingsScreen.DisplayRows.Select(row => row.Value(row.Next(faithful))).Skip(1).ShouldBe(["ON", "WHOLE STEPS", "SQUARE"]);
    }

    [Fact]
    public void Screen_ListsTheDisplayRowsAfterTheExtras_OnTheLastPages()
    {
        // Arrange: 11 switches + 6 extras + 4 display rows = 21 rows, 5 to a page.
        var screen = Open();

        // Act: the third page holds the last switch and the first four extras; the fourth the speed and steady sound extras and the first display rows; the fifth the rest.
        screen.Press(BiosKeys.PageDown);
        screen.Press(BiosKeys.PageDown);
        var third = Rows(screen);
        screen.Press(BiosKeys.PageDown);
        var fourth = Rows(screen);
        screen.Press(BiosKeys.PageDown);
        var fifth = Rows(screen);

        // Assert.
        screen.PageCount.ShouldBe(5);
        third.ShouldContain(row => row.Contains("PAGE 3/5", StringComparison.Ordinal));
        third.ShouldContain(row => row.Contains("[ ] EXTRA: CONVERSATION LOG", StringComparison.Ordinal));
        fourth.ShouldContain(row => row.Contains("[X] EXTRA: STEADY SOUND", StringComparison.Ordinal));
        fourth.ShouldContain(row => row.Contains("WINDOW SIZE: 960 X 720", StringComparison.Ordinal));
        fourth.ShouldContain(row => row.Contains("FULL SCREEN: OFF", StringComparison.Ordinal));
        fourth.ShouldContain(row => row.Contains("SCALING: FIT WINDOW", StringComparison.Ordinal));
        fifth.ShouldContain(row => row.Contains("PIXEL SHAPE: 4:3 (DOS)", StringComparison.Ordinal));
        fourth.ShouldNotContain(row => row.Contains("SELECT NON-CRASHING", StringComparison.Ordinal));
    }

    [Fact]
    public void Screen_ShowsTheIntroductionOnThePageOneOnly()
    {
        // Arrange.
        var screen = Open();

        // Act.
        var first = Rows(screen);
        screen.Press(BiosKeys.PageDown);
        var second = Rows(screen);

        // Assert.
        first.ShouldContain(row => row.Contains("SELECT NON-CRASHING BUGS OR NEW", StringComparison.Ordinal));
        first.ShouldContain(row => row.Contains("OPTIONAL ENHANCEMENTS.", StringComparison.Ordinal));
        second.ShouldNotContain(row => row.Contains("SELECT NON-CRASHING", StringComparison.Ordinal));
        second.ShouldNotContain(row => row.Contains("OPTIONAL ENHANCEMENTS.", StringComparison.Ordinal));
    }

    [Fact]
    public void Flip_OnADisplayRow_SavesAtOnce_AndShowsTheNewValue()
    {
        // Arrange.
        var screen = Open();
        MoveToDisplayRow(screen, 1);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        _saved.ShouldBe([new DisplaySettings { Fullscreen = true }]);
        screen.Display.Fullscreen.ShouldBeTrue();
        screen.Problem.ShouldBeNull();
        Rows(screen).ShouldContain(row => row.Contains("FULL SCREEN: ON", StringComparison.Ordinal));
    }

    [Fact]
    public void Flip_OnADisplayRow_ThatCannotBeSaved_KeepsTheOldValueAndSaysSo()
    {
        // Arrange.
        _problem = "DISK FULL";
        var screen = Open();
        MoveToDisplayRow(screen, 3);

        // Act.
        screen.Press(0x0020);

        // Assert.
        screen.Display.SquarePixels.ShouldBeFalse();
        screen.Problem.ShouldBe("DISK FULL");
        Rows(screen).ShouldContain(row => row.Contains("COULD NOT KEEP THE CHOICE:", StringComparison.Ordinal));
        Rows(screen).ShouldContain(row => row.Contains("PIXEL SHAPE: 4:3 (DOS)", StringComparison.Ordinal));
    }

    [Fact]
    public void Flip_OnASwitchRow_DoesNotTouchTheDisplayChoices()
    {
        var screen = Open();

        screen.Press(BiosKeys.Enter);
        screen.Press(BiosKeys.Down);
        screen.Press(BiosKeys.Enter);

        _saved.ShouldBeEmpty();
        screen.Display.ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void Constructor_NullDisplayOrSave_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, GameEnhancements.None, _ => null, null!, _ => null));
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, GameEnhancements.None, _ => null, new DisplaySettings(), null!));
    }

    private static void MoveToDisplayRow(SettingsScreen screen, int index)
    {
        for (int i = 0; i < SettingsScreen.Switches.Count + SettingsScreen.Extras.Count + index; i++)
        {
            screen.Press(BiosKeys.Down);
        }
    }

    private static List<string> Rows(SettingsScreen screen) => Enumerable.Range(0, 25).Select(screen.Screen.RowText).ToList();

    private SettingsScreen Open() => new(
        OriginalBugs.Faithful,
        _ => null,
        GameEnhancements.None,
        _ => null,
        new DisplaySettings(),
        display =>
        {
            if (_problem is null)
            {
                _saved.Add(display);
            }

            return _problem;
        });
}
