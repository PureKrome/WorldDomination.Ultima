using WorldDomination.Ultima.One.Domain.Launcher;
using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests.UltimaOneGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class SaveTests
{
    [Fact]
    public void Save_GivenARelativePort_ShouldRefuseAndWriteNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), "game.exe");

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("The port program must be a full path.");
        File.Exists(rig.SettingsPath).ShouldBeFalse();
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenALauncherFileThatCannotBeParsed_ShouldRefuseBeforeWritingEitherFile()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        const string original = "{ \"games\": oops // mine";
        File.WriteAllText(rig.LauncherSettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Launcher settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.LauncherSettingsPath).ShouldBe(original);
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenAChosenPort_ShouldWriteTheLauncherFileUnderTheGameId()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(rig.Temp("folder"), chosen);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBe(chosen);
        LauncherSettings.TryParse(File.ReadAllText(rig.LauncherSettingsPath)).ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBe(chosen);
        GameSettings.TryParse(File.ReadAllText(rig.SettingsPath)).ShouldNotBeNull().GameDirectory.ShouldBe(rig.Temp("folder"));
    }

    [Fact]
    public void Save_GivenThePortIsCleared_ShouldReturnToTheDefault()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Game.Save(null, rig.Temp("p.exe"));

        // Act.
        var result = rig.Game.Save(null, " ");

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
        rig.Game.ResolvePort().ShouldBe(new PortProgram(rig.Exe, PortSource.BesideLauncher));
    }

    [Fact]
    public void Save_GivenThePortIsUnchanged_ShouldNotCreateTheLauncherFile()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(rig.Temp("folder"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenTheLauncherFileCannotBeWritten_ShouldReportTheReason()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(rig.LauncherSettingsPath);

        // Act.
        var result = rig.Game.Save(null, rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldStartWith("The launcher settings could not be saved:");
    }

    [Fact]
    public void Save_GivenAnExistingFileThatCannotBeParsed_ShouldRefuseAndLeaveItAlone()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        const string original = "{ \"gameDirectoy\": typo, // mine";
        File.WriteAllText(rig.SettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.SettingsPath).ShouldBe(original);
    }

    [Fact]
    public void Save_GivenNullOrBlank_ShouldClearTheChoice()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Game.Save(rig.Temp("chosen"), null);

        // Act.
        var result = rig.Game.Save("  ", null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBeNull();
        rig.Game.ResolveFolder().ShouldBeNull();
    }

    [Fact]
    public void Save_GivenASavedPort_ShouldWriteTheSchemaTheGameParses()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("chosen");

        // Act.
        rig.Game.Save(chosen, null);

        // Assert.
        var parsed = GameSettings.TryParse(File.ReadAllText(rig.SettingsPath));
        parsed.ShouldNotBeNull().GameDirectory.ShouldBe(chosen);
    }
}
