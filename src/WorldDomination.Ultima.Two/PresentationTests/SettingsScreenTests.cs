using System.Reflection;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class SettingsScreenTests
{
    private readonly List<OriginalBugs> _saved = [];
    private string? _problem;

    [Fact]
    public void Switches_HaveExactlyOneRowPerOriginalBugProperty()
    {
        // Arrange: every bool property of OriginalBugs is a fix switch (U2-01); a bug added later without a row here fails this test.
        var properties = typeof(OriginalBugs).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(bool) && property.CanWrite)
            .Select(property => property.Name)
            .Order();

        // Act: the switch changes the property it names and no other.
        var changed = SettingsScreen.Switches
            .Select(row => typeof(OriginalBugs).GetProperties().Where(p => p.PropertyType == typeof(bool))
                .Where(p => (bool)p.GetValue(row.Set(OriginalBugs.Faithful, true))!).Select(p => p.Name).Single())
            .Order();

        // Assert.
        changed.ShouldBe(properties);
    }

    private static readonly GameEnhancements AllOff = new() { SteadySound = false };

    [Fact]
    public void Extras_HaveExactlyOneRowPerEnhancementAndAreOffByDefaultExceptTheSteadySound()
    {
        // Arrange.
        var flags = typeof(GameEnhancements).GetProperties().Where(property => property.PropertyType == typeof(bool)).ToList();

        // Act.
        var changed = SettingsScreen.Extras
            .Select(row => flags.Where(p => (bool)p.GetValue(row.Set(AllOff, true))!).Select(p => p.Name).Single());

        // Assert.
        changed.Order().ShouldBe(flags.Select(p => p.Name).Order());
        SettingsScreen.Extras.ShouldAllBe(row => row.Get(GameEnhancements.None) == (row.Title == "EXTRA: STEADY SOUND"));
    }

    [Fact]
    public void Press_EnterOnAnExtra_FlipsItAloneAndShowsIt()
    {
        // Arrange: the extras follow the fix switches (the scroll extra is six Ups from the first row).
        var saved = new List<GameEnhancements>();
        var screen = OpenWithExtras(extras =>
        {
            saved.Add(extras);
            return null;
        });
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Enhancements.ScrollHelmMap.ShouldBeTrue();
        screen.Bugs.ShouldBe(OriginalBugs.Faithful);
        saved.ShouldBe([new GameEnhancements { ScrollHelmMap = true }]);
        Rows(screen).ShouldContain(row => row.Contains("> [X] EXTRA: SCROLL HELM MAP", StringComparison.Ordinal));
        Rows(screen).ShouldContain(row => row.Contains("UP AND DOWN SCROLL THE V)IEW MAP", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_EnterOnTheSecondLastExtra_FlipsTheConversationLog()
    {
        // Arrange: Up from the first row wraps to the steady sound extra, a second to the speed extra, a third reaches the conversation log.
        var screen = OpenWithExtras(_ => null);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);
        screen.Press(BiosKeys.Up);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Enhancements.ShouldBe(new GameEnhancements { ConversationLog = true });
        Rows(screen).ShouldContain(row => row.Contains("> [X] EXTRA: CONVERSATION LOG", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_EnterOnAnExtraWhenSavingFails_KeepsTheOldChoiceAndShowsWhy()
    {
        // Arrange.
        var screen = OpenWithExtras(_ => "DISK FULL");
        screen.Press(BiosKeys.Up);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Enhancements.ShouldBe(GameEnhancements.None);
        screen.Screen.RowText(23).ShouldContain("DISK FULL");
    }

    [Fact]
    public void Switches_AreAllFaithfulByDefault()
    {
        // Assert.
        SettingsScreen.Switches.ShouldAllBe(row => !row.Get(OriginalBugs.Faithful));
    }

    [Fact]
    public void Press_Enter_FlipsTheSelectedSwitchAndKeepsIt()
    {
        // Arrange.
        var screen = Open();

        // Act.
        bool closed = screen.Press(BiosKeys.Enter);

        // Assert.
        closed.ShouldBeFalse();
        screen.Bugs.FixRaceShift.ShouldBeTrue();
        screen.Bugs.FixNameFirstByte.ShouldBeFalse();
        _saved.Single().FixRaceShift.ShouldBeTrue();
        screen.Screen.RowText(7).ShouldContain("[X]");
    }

    [Fact]
    public void Press_SpaceTwice_TurnsTheFixOffAgain()
    {
        // Arrange.
        var screen = Open();

        // Act.
        screen.Press(0x0020);
        screen.Press(0x0020);

        // Assert.
        screen.Bugs.FixRaceShift.ShouldBeFalse();
        _saved.Count.ShouldBe(2);
    }

    [Fact]
    public void Press_DownThenEnter_FlipsTheSecondSwitch()
    {
        // Arrange.
        var screen = Open();

        // Act.
        screen.Press(BiosKeys.Down);
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Bugs.FixNameFirstByte.ShouldBeTrue();
        screen.Bugs.FixRaceShift.ShouldBeFalse();
        screen.Selected.ShouldBe(1);
    }

    [Fact]
    public void Press_UpFromTheFirstRow_WrapsToTheLast()
    {
        // Arrange.
        var screen = Open();

        // Act.
        screen.Press(BiosKeys.Up);

        // Assert.
        screen.Selected.ShouldBe(SettingsScreen.Switches.Count - 1);
    }

    [Fact]
    public void Press_EnterWhenSavingFails_KeepsTheOldChoiceAndShowsWhy()
    {
        // Arrange.
        _problem = "DISK FULL";
        var screen = Open();

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Bugs.FixRaceShift.ShouldBeFalse();
        screen.Problem.ShouldBe("DISK FULL");
        Enumerable.Range(0, 25).Select(screen.Screen.RowText).ShouldContain(row => row.Contains("DISK FULL", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_Escape_Closes()
    {
        // Act and assert.
        Open().Press(BiosKeys.Escape).ShouldBeTrue();
    }

    [Fact]
    public void Press_AnotherKey_IsIgnored()
    {
        // Arrange.
        var screen = Open();

        // Act and assert.
        screen.Press(BiosKeys.Character('X')).ShouldBeFalse();
        _saved.ShouldBeEmpty();
    }

    [Fact]
    public void Constructor_ShowsTheStateOfEachSwitch()
    {
        // Arrange.
        var screen = new SettingsScreen(new OriginalBugs { FixNameFirstByte = true }, _ => null);

        // Assert.
        screen.Screen.RowText(7).ShouldContain("[ ]");
        screen.Screen.RowText(10).ShouldContain("[X]");
    }

    [Fact]
    public void Screen_EveryLineFitsTheScreen()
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
    public void Press_Escape_AfterPaging_Closes()
    {
        // Arrange.
        var screen = OpenMany(7);
        screen.Press(BiosKeys.PageDown);

        // Act and assert.
        screen.Press(BiosKeys.Escape).ShouldBeTrue();
    }

    [Fact]
    public void PageCapacity_IsFiveSwitchesOfThreeRows()
    {
        // Assert: rows 7 to 21, then the two message rows and the footer.
        SettingsScreen.PageCapacity.ShouldBe(5);
    }

    [Fact]
    public void Screen_RealRows_PageThroughToTheTimePeriodExtraWithinTheScreen()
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
    public void Screen_WithOnePage_ShowsNoPageIndicator()
    {
        // Arrange.
        var screen = OpenMany(SettingsScreen.PageCapacity);

        // Assert.
        screen.PageCount.ShouldBe(1);
        Rows(screen).ShouldNotContain(row => row.Contains("PAGE", StringComparison.Ordinal) && !row.Contains("PGUP", StringComparison.Ordinal));
    }

    [Fact]
    public void Screen_WithManySwitches_ShowsOnePageAndTheIndicator()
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
    public void Press_PageDown_ShowsTheNextPageAndWraps()
    {
        // Arrange.
        var screen = OpenMany(7);

        // Act.
        screen.Press(BiosKeys.PageDown);

        // Assert.
        screen.Page.ShouldBe(1);
        screen.Selected.ShouldBe(5);
        Rows(screen)[7].ShouldContain("SWITCH 5");
        Rows(screen).ShouldContain(row => row.Contains("PAGE 2/2", StringComparison.Ordinal));
        Rows(screen).ShouldNotContain(row => row.Contains("SWITCH 0 ", StringComparison.Ordinal));

        screen.Press(BiosKeys.PageDown);
        screen.Page.ShouldBe(0);
        screen.Selected.ShouldBe(0);
    }

    [Fact]
    public void Press_PageUp_GoesBackAndWrapsToTheLastPage()
    {
        // Arrange.
        var screen = OpenMany(7);

        // Act.
        screen.Press(BiosKeys.PageUp);

        // Assert.
        screen.Page.ShouldBe(1);
        screen.Selected.ShouldBe(5);
    }

    [Fact]
    public void Press_DownAtTheEndOfAPage_MovesToTheNextPage()
    {
        // Arrange.
        var screen = OpenMany(7);
        for (int i = 0; i < 5; i++)
        {
            screen.Press(BiosKeys.Down);
        }

        // Assert.
        screen.Selected.ShouldBe(5);
        screen.Page.ShouldBe(1);

        // Act: Up goes back across the page edge.
        screen.Press(BiosKeys.Up);

        // Assert.
        screen.Selected.ShouldBe(4);
        screen.Page.ShouldBe(0);
    }

    [Fact]
    public void Press_EnterOnTheSecondPage_FlipsThatSwitch()
    {
        // Arrange.
        var flipped = new List<int>();
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null, Many(7, flipped));
        screen.Press(BiosKeys.PageDown);
        screen.Press(BiosKeys.Down);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        flipped.ShouldBe([6]);
    }

    [Fact]
    public void Press_WithTheMessageShown_ShowsBothLinesAndLeavesTheList()
    {
        // Arrange.
        _problem = "DISK FULL";
        var screen = Open();

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        screen.Screen.RowText(22).ShouldContain("COULD NOT KEEP THE CHOICE:");
        screen.Screen.RowText(23).ShouldContain("DISK FULL");
        screen.Screen.RowText(24).ShouldContain("ESC: BACK");
    }

    [Fact]
    public void Constructor_NoSwitches_Throws()
    {
        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, []));
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(null!, _ => null));
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, null!));
    }

    private static List<string> Rows(SettingsScreen screen) => Enumerable.Range(0, 25).Select(screen.Screen.RowText).ToList();

    private static List<BugSwitch> Many(int count, List<int>? flipped = null) =>
        Enumerable.Range(0, count)
            .Select(i => new BugSwitch($"SWITCH {i} ", $"DESCRIPTION {i}", _ => false, (bugs, _) =>
            {
                flipped?.Add(i);
                return bugs;
            }))
            .ToList();

    private static SettingsScreen OpenWithExtras(Func<GameEnhancements, string?> save) => new(OriginalBugs.Faithful, _ => null, GameEnhancements.None, save);

    private SettingsScreen OpenMany(int count) => new(OriginalBugs.Faithful, _ => null, Many(count));

    private SettingsScreen Open() => new(OriginalBugs.Faithful, bugs =>
    {
        if (_problem is null)
        {
            _saved.Add(bugs);
        }

        return _problem;
    });
}
