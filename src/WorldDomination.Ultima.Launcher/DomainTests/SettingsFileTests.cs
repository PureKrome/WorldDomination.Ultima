using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class SettingsFileTests
{
    [Fact]
    public void Save_ThenRead_RoundTripsAndCreatesFolders()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("a", "b", "settings.json");
        var file = new SettingsFile(path);

        // Act.
        var result = file.Save(new GameSettings { GameDirectory = temp.Combine("game") });
        var read = file.Read();

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        read.GameDirectory.ShouldBe(temp.Combine("game"));
        File.ReadAllText(path).ShouldContain("\"gameDirectory\"");
    }

    [Fact]
    public void Save_ExistingFile_ReplacesItAndLeavesNoTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{\"gameDirectory\":\"old\"}");
        var file = new SettingsFile(path);

        // Act.
        var result = file.Save(new GameSettings { GameDirectory = temp.Combine("new") });

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        file.Read().GameDirectory.ShouldBe(temp.Combine("new"));
        Directory.GetFiles(temp.Path).ShouldBe([path]);
    }

    [Fact]
    public void Save_FolderPathIsAFile_ReturnsFailedAndLeavesNoTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string blocker = temp.Combine("blocker");
        File.WriteAllText(blocker, "x");
        var file = new SettingsFile(Path.Combine(blocker, "settings.json"));

        // Act.
        var result = file.Save(new GameSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldStartWith("The settings could not be saved:");
        Directory.GetFiles(temp.Path).ShouldBe([blocker]);
    }

    [Fact]
    public void Save_TargetIsADirectory_ReturnsFailedAndRemovesTempFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);
        var file = new SettingsFile(path);

        // Act.
        var result = file.Save(new GameSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        Directory.GetFiles(temp.Path).ShouldBeEmpty();
    }

    [Fact]
    public void Save_NoPath_ReturnsFailed()
    {
        // Arrange.
        var file = new SettingsFile(null);

        // Act.
        var result = file.Save(new GameSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
    }

    [Fact]
    public void Save_RootPathWithoutFolder_ReturnsFailed()
    {
        // Arrange.
        var file = new SettingsFile(Path.GetPathRoot(Path.GetTempPath()));

        // Act.
        var result = file.Save(new GameSettings());

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
    }

    [Fact]
    public void Read_MissingFile_ReturnsDefaults()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var file = new SettingsFile(temp.Combine("settings.json"));

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_CorruptFile_ReturnsDefaultsAndDoesNotChangeIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ not json");
        var file = new SettingsFile(path);

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
        File.ReadAllText(path).ShouldBe("{ not json");
    }

    [Fact]
    public void Read_FileIsADirectory_ReturnsDefaults()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "x"), "x");
        var file = new SettingsFile(path);

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_NoPath_ReturnsDefaults()
    {
        // Arrange and act.
        var read = new SettingsFile(null).Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_HandEditedFile_AcceptsCommentsAndCase()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ // mine\n \"GameDirectory\": \"x\", }");

        // Act.
        var read = new SettingsFile(path).Read();

        // Assert.
        read.GameDirectory.ShouldBe("x");
    }

    [Fact]
    public void ForCurrentUser_OnThisMachine_UsesTheGamesOwnLocation()
    {
        // Arrange and act.
        var file = SettingsFile.ForCurrentUser();

        // Assert.
        file.FilePath.ShouldBe(SettingsLocation.Resolve(SettingsEnvironment.Current()));
    }

    [Theory]
    [InlineData(SettingsPlatform.Windows, "docs", null, null)]
    [InlineData(SettingsPlatform.Linux, null, "home", null)]
    [InlineData(SettingsPlatform.MacOs, null, "home", null)]
    public void Resolve_PlatformsWithRelativeBase_ReturnsNull(SettingsPlatform platform, string? documents, string? home, string? xdg)
    {
        // Arrange.
        var environment = new SettingsEnvironment(platform, documents, home, xdg);

        // Act.
        string? path = SettingsLocation.Resolve(environment);

        // Assert.
        path.ShouldBeNull();
    }

    [Fact]
    public void Resolve_AbsoluteFolders_PutSettingsUnderTheUltima1Folder()
    {
        // Arrange.
        string root = Path.GetFullPath(Path.GetTempPath());
        var windows = new SettingsEnvironment(SettingsPlatform.Windows, root, null, null);
        var mac = new SettingsEnvironment(SettingsPlatform.MacOs, null, root, null);
        var xdg = new SettingsEnvironment(SettingsPlatform.Linux, null, null, root);
        var linuxHome = new SettingsEnvironment(SettingsPlatform.Linux, null, root, "relative");

        // Act.
        string?[] paths =
        [
            SettingsLocation.Resolve(windows),
            SettingsLocation.Resolve(mac),
            SettingsLocation.Resolve(xdg),
            SettingsLocation.Resolve(linuxHome)
        ];

        // Assert.
        paths[0].ShouldBe(Path.Combine(root, "Games", "world-domination.ultima", "ultima1", "settings.json"));
        paths[1].ShouldBe(Path.Combine(root, "Library", "Application Support", "world-domination.ultima", "ultima1", "settings.json"));
        paths[2].ShouldBe(Path.Combine(root, "world-domination.ultima", "ultima1", "settings.json"));
        paths[3].ShouldBe(Path.Combine(root, ".config", "world-domination.ultima", "ultima1", "settings.json"));
    }
}
