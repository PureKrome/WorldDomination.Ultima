using WorldDomination.Ultima.One.Domain.Launcher;
using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests.UltimaTwoGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class SaveTests
{
    [Fact]
    public void Save_GivenAFullPath_ShouldStoreItAndResolveToIt()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(null, chosen);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBe(chosen);
        rig.Game.ResolvePort().ShouldBe(new PortProgram(chosen, PortSource.Chosen));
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
    public void Save_GivenARelativePath_ShouldRefuseAndChangeNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(null, "rel/p.exe");

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }

    [Fact]
    public void Save_GivenAnUnreadableSettingsFile_ShouldRefuseAndNotOverwriteIt()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        File.WriteAllText(rig.LauncherSettingsPath, "{ not json");

        // Act.
        var result = rig.Game.Save(null, rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(rig.LauncherSettingsPath).ShouldBe("{ not json");
    }

    [Fact]
    public void Save_GivenAFolder_ShouldKeepTheOtherKeysAndWriteTheKeyThePortReads()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        File.WriteAllText(rig.SettingsPath, "{ \"video\": \"cga\", \"fixRaceShift\": true }");
        string chosen = rig.Temp("u2");

        // Act.
        var result = rig.Game.Save(chosen, null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBe(chosen);
        string text = File.ReadAllText(rig.SettingsPath);
        text.ShouldContain("\"gameDirectory\"");
        text.ShouldContain("fixRaceShift");
        text.ShouldContain("\"video\"");
        GameSettings.TryParse(text).ShouldNotBeNull().GameDirectory.ShouldBe(chosen);
    }

    [Fact]
    public void Save_GivenTheFolderIsCleared_ShouldRemoveTheKeyAndKeepTheRest()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        File.WriteAllText(rig.SettingsPath, "{ \"fixRaceShift\": true }");
        rig.Game.Save(rig.Temp("u2"), null);

        // Act.
        var result = rig.Game.Save("  ", null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBeNull();
        File.ReadAllText(rig.SettingsPath).ShouldContain("fixRaceShift");
    }

    [Fact]
    public void Save_GivenARelativeFolder_ShouldRefuseAndChangeNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save("rel/u2", rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.Exists(rig.SettingsPath).ShouldBeFalse();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }

    [Fact]
    public void Save_GivenAnUnreadablePortSettingsFile_ShouldRefuseAndWriteNeitherFile()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        const string original = "{ \"gameDirectoy\": typo, // mine";
        File.WriteAllText(rig.SettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.SettingsPath).ShouldBe(original);
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenAnUnreadableLauncherSettingsFile_ShouldRefuseBeforeTheFolderIsWritten()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        File.WriteAllText(rig.LauncherSettingsPath, "{ not json");

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenAFolderAndAPort_ShouldStoreBoth()
    {
        // Arrange.
        using var rig = new Rig();
        string folder = rig.Temp("u2");
        string port = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(folder, port);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBe(folder);
        rig.Game.ChosenPortProgram.ShouldBe(port);
    }

    [Fact]
    public void Save_GivenTheFolderIsUnwritable_ShouldReportItAndLeaveThePortUnchanged()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(rig.SettingsPath);

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }
}
