using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class LauncherSettingsFileTests
{
    [Fact]
    public void Save_ThenRead_RoundTripsAndCreatesFolders()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("a", "b", "settings.json");
        var file = new LauncherSettingsFile(path);

        // Act.
        var result = file.Save(new LauncherSettings().WithExecutablePath("ultima1", temp.Combine("p.exe")));
        var read = file.Read();

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        read.ExecutablePathOf("ultima1").ShouldBe(temp.Combine("p.exe"));
        string text = File.ReadAllText(path);
        text.ShouldContain("\"games\"");
        text.ShouldContain("\"ultima1\"");
        text.ShouldContain("\"executablePath\"");
        Directory.GetFiles(temp.Combine("a", "b"), "*.tmp").ShouldBeEmpty();
    }

    [Fact]
    public void ReadChecked_MissingNoPathCorruptAndGoodFiles_ReportUnreadableOnlyForCorrupt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string good = temp.Combine("good.json");
        string bad = temp.Combine("bad.json");
        File.WriteAllText(good, """{ "games": { "ultima1": { "executablePath": "x" } } }""");
        File.WriteAllText(bad, "nope");

        // Act.
        var missing = new LauncherSettingsFile(temp.Combine("none.json")).ReadChecked();
        var noPath = new LauncherSettingsFile(null).ReadChecked();
        var goodResult = new LauncherSettingsFile(good).ReadChecked();
        var badResult = new LauncherSettingsFile(bad).ReadChecked();

        // Assert.
        missing.Unreadable.ShouldBeFalse();
        noPath.Unreadable.ShouldBeFalse();
        goodResult.Unreadable.ShouldBeFalse();
        goodResult.Settings.ExecutablePathOf("ultima1").ShouldBe("x");
        badResult.Unreadable.ShouldBeTrue();
        badResult.Settings.ExecutablePathOf("ultima1").ShouldBeNull();
    }

    [Fact]
    public void ReadChecked_PathIsADirectory_CountsAsMissing()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);

        // Act and assert. A directory is not a file, so it counts as missing and the later save fails with a reason.
        new LauncherSettingsFile(path).ReadChecked().Unreadable.ShouldBeFalse();
    }

    [Fact]
    public void Read_ForgivingText_AcceptsCommentsTrailingCommasAndAnyCase()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ // mine\n \"GAMES\": { \"ultima1\": { \"ExecutablePath\": \"x\", }, }, }");

        // Act.
        var read = new LauncherSettingsFile(path).Read();

        // Assert.
        read.ExecutablePathOf("ultima1").ShouldBe("x");
    }

    [Fact]
    public void WithExecutablePath_OtherGamesAndUnknownKeys_ArePreserved()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(
            path,
            """{ "theme": "dark", "games": { "ultima2": { "executablePath": "two", "note": 7 }, "ultima1": { "extra": true } } }""");
        var file = new LauncherSettingsFile(path);

        // Act.
        file.Save(file.Read().WithExecutablePath("ultima1", "one"));
        string text = File.ReadAllText(path);
        var read = file.Read();

        // Assert.
        read.ExecutablePathOf("ultima1").ShouldBe("one");
        read.ExecutablePathOf("ultima2").ShouldBe("two");
        text.ShouldContain("\"theme\"");
        text.ShouldContain("\"note\"");
        text.ShouldContain("\"extra\"");
    }

    [Fact]
    public void WithExecutablePath_Cleared_RemovesTheValueButKeepsTheGameEntry()
    {
        // Arrange.
        var settings = new LauncherSettings().WithExecutablePath("ultima1", "x");

        // Act.
        var cleared = settings.WithExecutablePath("ultima1", null);

        // Assert.
        cleared.ExecutablePathOf("ultima1").ShouldBeNull();
        cleared.Games.ShouldNotBeNull().ShouldContainKey("ultima1");
        settings.ExecutablePathOf("ultima1").ShouldBe("x");
    }

    [Fact]
    public void ExecutablePathOf_NullGamesNullEntryOrBlank_ReturnsNull()
    {
        // Arrange.
        var nullEntry = LauncherSettings.TryParse("""{ "games": { "ultima1": null } }""");
        var blank = LauncherSettings.TryParse("""{ "games": { "ultima1": { "executablePath": "  " } } }""");

        // Act and assert.
        new LauncherSettings().ExecutablePathOf("ultima1").ShouldBeNull();
        nullEntry.ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBeNull();
        blank.ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBeNull();
        nullEntry.WithExecutablePath("ultima1", "x").ExecutablePathOf("ultima1").ShouldBe("x");
    }

    [Fact]
    public void Save_NoPerUserFolder_Fails()
    {
        // Arrange and act.
        var result = new LauncherSettingsFile(null).Save(new LauncherSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("This system has no per-user folder to keep settings in.");
    }

    [Fact]
    public void Save_PathWithoutFolder_Fails()
    {
        // Arrange and act.
        var result = new LauncherSettingsFile(Path.GetPathRoot(Path.GetTempPath())).Save(new LauncherSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("The settings path has no folder.");
    }

    [Fact]
    public void PathFor_Windows_SitsBesideTheGameFolderUnderTheSameRoot()
    {
        // Arrange.
        string documents = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "docs"));
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, documents, null, null);

        // Act.
        string? launcher = LauncherSettingsFile.PathFor(environment);

        // Assert.
        launcher.ShouldBe(Path.Combine(documents, "Games", "world-domination.ultima", "settings.json"));
        Path.GetDirectoryName(Path.GetDirectoryName(SettingsLocation.Resolve(environment))).ShouldBe(Path.GetDirectoryName(launcher));
    }

    [Fact]
    public void PathFor_NoPerUserFolder_IsNull() =>
        LauncherSettingsFile.PathFor(new SettingsEnvironment(SettingsPlatform.Windows, null, null, null)).ShouldBeNull();

    [Fact]
    public void ForCurrentUser_ReturnsTheCurrentMachinesPath() =>
        new LauncherSettingsFile(LauncherSettingsFile.PathFor(SettingsEnvironment.Current())).FilePath
            .ShouldBe(LauncherSettingsFile.ForCurrentUser().FilePath);
}

public sealed class PortProgramTests
{
    private static readonly string Default = Path.GetFullPath("default.exe");

    [Fact]
    public void Resolve_Blank_UsesTheDefaultBesideTheLauncher()
    {
        // Arrange and act.
        var port = PortProgram.Resolve(null, Default);

        // Assert.
        port.ShouldBe(new PortProgram(Default, PortSource.BesideLauncher));
        port.Line.ShouldBe($"Port program: {Default} (beside the launcher)");
    }

    [Fact]
    public void Resolve_FullPath_WinsOverTheDefault()
    {
        // Arrange.
        string chosen = Path.GetFullPath("chosen.exe");

        // Act.
        var port = PortProgram.Resolve(chosen, Default);

        // Assert.
        port.ShouldBe(new PortProgram(chosen, PortSource.Chosen));
        port.SourceText.ShouldBe("chosen in Settings");
    }

    [Fact]
    public void Resolve_RelativePath_IsUnusableAndFallsBack()
    {
        // Arrange and act.
        var port = PortProgram.Resolve("rel/chosen.exe", Default);

        // Assert.
        port.Path.ShouldBe(Default);
        port.Source.ShouldBe(PortSource.BesideLauncher);
        port.ChosenUnusable.ShouldBeTrue();
        port.SourceText.ShouldBe("beside the launcher; the path chosen in Settings is not a full path");
    }
}
