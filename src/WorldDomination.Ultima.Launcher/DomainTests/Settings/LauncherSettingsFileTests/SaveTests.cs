namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsFileTests;

public sealed class SaveTests
{
    [Fact]
    public void Save_GivenANewPath_ShouldRoundTripThroughReadAndCreateFolders()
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
    public void Save_GivenNoPerUserFolder_ShouldFail()
    {
        // Arrange and act.
        var result = new LauncherSettingsFile(null).Save(new LauncherSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("This system has no per-user folder to keep settings in.");
    }

    [Fact]
    public void Save_GivenAPathWithoutAFolder_ShouldFail()
    {
        // Arrange and act.
        var result = new LauncherSettingsFile(Path.GetPathRoot(Path.GetTempPath())).Save(new LauncherSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("The settings path has no folder.");
    }
}
