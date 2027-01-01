namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

/// <summary>The commands without the dungeon on their keys (docs/ultima2/exe/ULTIMAII-commands.md). Their rules are tested in the Domain.</summary>
public sealed class ToggleSettingsTests : GameSessionTestsBase
{
    [Fact]
    public void ToggleSettings_GivenTheGame_ShouldOpenThePausedScreenAndSaveAChange()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);
        session.Advance(TimeSpan.FromSeconds(5));
        bool openWhilePaused = session.SettingsOpen;
        session.Press(BiosKeys.Escape);

        // Assert.
        openWhilePaused.ShouldBeTrue();
        session.SettingsOpen.ShouldBeFalse();
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        _saved.Single().FixRaceShift.ShouldBeTrue();
    }

    [Fact]
    public void ToggleSettings_GivenItIsCalledTwice_ShouldClose()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.ToggleSettings();

        // Assert.
        session.SettingsOpen.ShouldBeFalse();
    }

    [Fact]
    public void ToggleSettings_GivenTheScrollExtraTurnedOn_ShouldApplyAtOnceAndSaveIt()
    {
        // Arrange: the extra is the first of the last nine rows (six extras, then four display rows), ten Ups from the first.
        var session = ViewingHelmMap();

        // Act.
        session.ToggleSettings();
        for (int i = 0; i < 10; i++)
        {
            session.Press(BiosKeys.Up);
        }

        session.Press(BiosKeys.Enter);
        session.Press(BiosKeys.Escape);
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        _savedExtras.ShouldBe([new GameEnhancements { ScrollHelmMap = true }]);
        TopRow(session).ShouldBe(4);
    }

    [Fact]
    public void ToggleSettings_GivenAChangeMadeBeforeCreation_ShouldApplyToTheNextCharacterForm()
    {
        // Arrange: with the race-shift fix on, a wrong key at the TYPE step does not shift the race byte (bugs row 8).
        var session = NewSession();
        ToTitle(session);
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);
        session.Press(BiosKeys.Escape);

        // Act.
        Type(session, 'c');

        // Assert: the form is open; the fix reached it through BootSession.Bugs.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
        _saved.Single().FixRaceShift.ShouldBeTrue();
    }

    [Fact]
    public void ToggleSettings_GivenSavingFails_ShouldShowTheProblemAndKeepTheOldChoice()
    {
        // Arrange.
        _saveProblem = "NO FOLDER";
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);

        // Assert.
        _saved.ShouldBeEmpty();
        session.SettingsOpen.ShouldBeTrue();
    }
}
