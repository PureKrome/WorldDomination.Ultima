namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

/// <summary>
/// <para>Issue #302: NO SOUND DEVICE on row 24 for three seconds when the device is seen failing, and the constant line on the settings screen.</para>
/// <para>The port's version line on the F1 settings screen (#307): row 1, under the title, and nothing else moves.</para>
/// </summary>
public sealed class ScreenTests : SettingsScreenTestsBase
{
    [Theory]
    [InlineData(true, "AUDIO: OK")]
    [InlineData(false, "AUDIO: FAILED (SEE AUDIO.LOG)")]
    public void Screen_GivenTheAudioState_ShouldShowItOnRowFive(bool working, string expected)
    {
        // Arrange.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null) { AudioWorking = working };

        // Assert.
        screen.Screen.RowText(5).TrimEnd().ShouldBe(expected);
    }

    [Fact]
    public void Screen_GivenTheLastPages_ShouldListTheDisplayRowsAfterTheExtras()
    {
        // Arrange: 11 switches + 6 extras + 4 display rows = 21 rows, 5 to a page.
        var screen = OpenDisplay();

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
    public void Screen_GivenPageOneAndAnotherPage_ShouldShowTheIntroductionOnPageOneOnly()
    {
        // Arrange.
        var screen = OpenDisplay();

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
    public void Screen_GivenTheScreen_ShouldFitEveryLineOnTheScreen()
    {
        // Arrange.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null);
        var rows = Enumerable.Range(0, 25).Select(screen.Screen.RowText).ToList();
        screen.Press(BiosKeys.PageDown);
        rows.AddRange(Enumerable.Range(0, 25).Select(screen.Screen.RowText));
        screen.Press(BiosKeys.PageDown);
        rows.AddRange(Enumerable.Range(0, 25).Select(screen.Screen.RowText));

        // Assert: nothing was cut at column 40.
        foreach (var row in SettingsScreen.Switches)
        {
            rows.ShouldContain(text => text.Contains(row.Description, StringComparison.Ordinal));
            rows.ShouldContain(text => text.Contains(row.Title, StringComparison.Ordinal));
        }

        rows.ShouldContain(text => text.Contains("ESC: BACK", StringComparison.Ordinal));
    }

    [Fact]
    public void Screen_GivenTheRealRows_ShouldPageThroughToTheTimePeriodExtraWithinTheScreen()
    {
        // Arrange: eleven fix switches and five extras are four pages of five (the third holds the eleventh switch and the first four extras, the fourth the speed extra).
        var saved = new List<GameEnhancements>();
        var screen = OpenWithExtras(extras =>
        {
            saved.Add(extras);
            return null;
        });

        // Act: Page Down twice, then flip the second extra (the third row: the eleventh switch, the first extra, then this one).
        screen.Press(BiosKeys.PageDown);
        screen.Press(BiosKeys.PageDown);
        screen.Press(BiosKeys.Down);
        screen.Press(BiosKeys.Down);
        screen.Press(BiosKeys.Enter);
        var rows = Rows(screen);

        // Assert.
        screen.PageCount.ShouldBe(4);
        rows.ShouldContain(row => row.Contains("PAGE 3/4", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("> [X] EXTRA: SHOW TIME PERIOD", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("ROW 24 SHOWS THE TIME PERIOD", StringComparison.Ordinal));
        rows.ShouldAllBe(row => row.Length == 40);
        saved.ShouldBe([new GameEnhancements { ShowTimePeriod = true }]);
    }

    [Fact]
    public void Screen_GivenOnePage_ShouldShowNoPageIndicator()
    {
        // Arrange.
        var screen = OpenMany(SettingsScreen.PageCapacity);

        // Assert.
        screen.PageCount.ShouldBe(1);
        Rows(screen).ShouldNotContain(row => row.Contains("PAGE", StringComparison.Ordinal) && !row.Contains("PGUP", StringComparison.Ordinal));
    }

    [Fact]
    public void Screen_GivenManySwitches_ShouldShowOnePageAndTheIndicator()
    {
        // Arrange: 7 switches need two pages.
        var screen = OpenMany(7);
        var rows = Rows(screen);

        // Assert.
        screen.PageCount.ShouldBe(2);
        rows.ShouldContain(row => row.Contains("PAGE 1/2", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("PGUP/PGDN", StringComparison.Ordinal));
        rows.ShouldContain(row => row.Contains("SWITCH 4 ", StringComparison.Ordinal));
        rows.ShouldNotContain(row => row.Contains("SWITCH 5 ", StringComparison.Ordinal));
        rows[7].ShouldContain("SWITCH 0");
        rows[10].ShouldContain("SWITCH 1");
    }

    [Fact]
    public void Screen_GivenTheTitle_ShouldShowTheVersionUnderIt()
    {
        // Arrange and act.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null);

        // Assert.
        screen.Screen.RowText(0).ShouldContain("ULTIMA II SETTINGS");
        screen.Screen.RowText(1).TrimEnd().ShouldBe(new string(' ', 9) + "VERSION " + ProductVersion.Current);
        screen.Screen.RowText(2).ShouldStartWith("SELECT NON-CRASHING BUGS");
    }

    [Fact]
    public void Screen_GivenALaterPage_ShouldStillShowTheVersion()
    {
        // Arrange.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null);

        // Act.
        screen.Press(BiosKeys.PageDown);

        // Assert.
        screen.Screen.RowText(1).ShouldContain("VERSION " + ProductVersion.Current);
    }
}
