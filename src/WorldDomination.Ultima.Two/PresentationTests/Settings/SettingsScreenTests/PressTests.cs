namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class PressTests : SettingsScreenTestsBase
{
    [Fact]
    public void Press_GivenEnterOnAnExtra_ShouldFlipItAloneAndShowIt()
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
    public void Press_GivenEnterOnTheSecondLastExtra_ShouldFlipTheConversationLog()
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
    public void Press_GivenEnterOnAnExtraWhenSavingFails_ShouldKeepTheOldChoiceAndShowWhy()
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
    public void Press_GivenEnterOnADisplayRow_ShouldSaveAtOnceAndShowTheNewValue()
    {
        // Arrange.
        var screen = OpenDisplay();
        MoveToDisplayRow(screen, 1);

        // Act.
        screen.Press(BiosKeys.Enter);

        // Assert.
        _savedDisplays.ShouldBe([new DisplaySettings { Fullscreen = true }]);
        screen.Display.Fullscreen.ShouldBeTrue();
        screen.Problem.ShouldBeNull();
        Rows(screen).ShouldContain(row => row.Contains("FULL SCREEN: ON", StringComparison.Ordinal));
    }

    [Fact]
    public void Press_GivenEnter_ShouldFlipTheSelectedSwitchAndKeepIt()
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
    public void Press_GivenADisplayRowThatCannotBeSaved_ShouldKeepTheOldValueAndSaySo()
    {
        // Arrange.
        _problem = "DISK FULL";
        var screen = OpenDisplay();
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
    public void Press_GivenSpaceTwice_ShouldTurnTheFixOffAgain()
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
    public void Press_GivenDownThenEnter_ShouldFlipTheSecondSwitch()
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
    public void Press_GivenEnterOnASwitchRow_ShouldNotTouchTheDisplayChoices()
    {
        var screen = OpenDisplay();

        screen.Press(BiosKeys.Enter);
        screen.Press(BiosKeys.Down);
        screen.Press(BiosKeys.Enter);

        _savedDisplays.ShouldBeEmpty();
        screen.Display.ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void Press_GivenUpFromTheFirstRow_ShouldWrapToTheLast()
    {
        // Arrange.
        var screen = Open();

        // Act.
        screen.Press(BiosKeys.Up);

        // Assert.
        screen.Selected.ShouldBe(SettingsScreen.Switches.Count - 1);
    }

    [Fact]
    public void Press_GivenEnterWhenSavingFails_ShouldKeepTheOldChoiceAndShowWhy()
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
    public void Press_GivenEscape_ShouldClose()
    {
        // Act and assert.
        Open().Press(BiosKeys.Escape).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenAnotherKey_ShouldIgnoreIt()
    {
        // Arrange.
        var screen = Open();

        // Act and assert.
        screen.Press(BiosKeys.Character('X')).ShouldBeFalse();
        _saved.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenEscapeAfterPaging_ShouldClose()
    {
        // Arrange.
        var screen = OpenMany(7);
        screen.Press(BiosKeys.PageDown);

        // Act and assert.
        screen.Press(BiosKeys.Escape).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenPageDown_ShouldShowTheNextPageAndWrap()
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
    public void Press_GivenPageUp_ShouldGoBackAndWrapToTheLastPage()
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
    public void Press_GivenDownAtTheEndOfAPage_ShouldMoveToTheNextPage()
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
    public void Press_GivenEnterOnTheSecondPage_ShouldFlipThatSwitch()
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
    public void Press_GivenTheMessageIsShown_ShouldShowBothLinesAndLeaveTheList()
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
}
