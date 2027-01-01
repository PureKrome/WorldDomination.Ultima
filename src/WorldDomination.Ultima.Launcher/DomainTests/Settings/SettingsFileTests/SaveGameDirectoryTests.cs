namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class SaveGameDirectoryTests
{
    [Fact]
    public void SaveGameDirectory_GivenANewPath_ShouldRoundTripThroughReadAndCreateFolders()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("a", "b", "settings.json");
        var file = new SettingsFile(path);

        // Act.
        var result = file.SaveGameDirectory(temp.Combine("game"));
        var read = file.Read();

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        read.GameDirectory.ShouldBe(temp.Combine("game"));
        File.ReadAllText(path).ShouldContain("\"gameDirectory\"");
    }

    [Fact]
    public void SaveGameDirectory_GivenAnExistingFile_ShouldReplaceItAndLeaveNoTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{\"gameDirectory\":\"old\"}");
        var file = new SettingsFile(path);

        // Act.
        var result = file.SaveGameDirectory(temp.Combine("new"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        file.Read().GameDirectory.ShouldBe(temp.Combine("new"));
        Directory.GetFiles(temp.Path).ShouldBe([path]);
    }

    [Fact]
    public void SaveGameDirectory_GivenTheFolderPathIsAFile_ShouldReturnFailedAndLeaveNoTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string blocker = temp.Combine("blocker");
        File.WriteAllText(blocker, "x");
        var file = new SettingsFile(Path.Combine(blocker, "settings.json"));

        // Act.
        var result = file.SaveGameDirectory(null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldStartWith("The settings could not be saved:");
        Directory.GetFiles(temp.Path).ShouldBe([blocker]);
    }

    [Fact]
    public void SaveGameDirectory_GivenTheTargetIsADirectory_ShouldReturnFailedAndRemoveTheTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);
        var file = new SettingsFile(path);

        // Act.
        var result = file.SaveGameDirectory(null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        Directory.GetFiles(temp.Path).ShouldBeEmpty();
    }

    [Fact]
    public void SaveGameDirectory_GivenNoPath_ShouldReturnFailed()
    {
        // Arrange.
        var file = new SettingsFile(null);

        // Act.
        var result = file.SaveGameDirectory(null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
    }

    [Fact]
    public void SaveGameDirectory_GivenARootPathWithoutAFolder_ShouldReturnFailed()
    {
        // Arrange.
        var file = new SettingsFile(Path.GetPathRoot(Path.GetTempPath()));

        // Act.
        var result = file.SaveGameDirectory(null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
    }

    [Fact]
    public void SaveGameDirectory_GivenExistingUnknownKeys_ShouldKeepThemAndRemoveTheValueWhenCleared()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, """{ "video": "cga", "future": true }""");
        var file = new SettingsFile(path);

        // Act.
        file.SaveGameDirectory(temp.Combine("g")).ShouldBeOfType<SaveResult.Saved>();
        string withFolder = File.ReadAllText(path);
        file.SaveGameDirectory(null).ShouldBeOfType<SaveResult.Saved>();
        string cleared = File.ReadAllText(path);

        // Assert.
        withFolder.ShouldContain("gameDirectory");
        withFolder.ShouldContain("\"future\": true");
        withFolder.ShouldContain("\"video\": \"cga\"");
        cleared.ShouldNotContain("gameDirectory");
        cleared.ShouldContain("\"future\": true");
    }

    [Fact]
    public void SaveGameDirectory_GivenAnUnreadableFile_ShouldNotOverwriteIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ not json");

        // Act.
        var result = new SettingsFile(path).SaveGameDirectory(temp.Combine("g"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(path).ShouldBe("{ not json");
    }
}
