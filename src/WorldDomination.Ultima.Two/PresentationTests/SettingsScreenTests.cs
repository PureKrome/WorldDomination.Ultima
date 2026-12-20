using System.Reflection;
using WorldDomination.Ultima.Two.Domain.Bugs;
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

        // Assert: nothing was cut at column 40.
        foreach (var row in SettingsScreen.Switches)
        {
            rows.ShouldContain(text => text.Contains(row.Description, StringComparison.Ordinal));
            rows.ShouldContain(text => text.Contains(row.Title, StringComparison.Ordinal));
        }

        rows.ShouldContain(text => text.Contains("ESC: BACK", StringComparison.Ordinal));
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(null!, _ => null));
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, null!));
    }

    private SettingsScreen Open() => new(OriginalBugs.Faithful, bugs =>
    {
        if (_problem is null)
        {
            _saved.Add(bugs);
        }

        return _problem;
    });
}
