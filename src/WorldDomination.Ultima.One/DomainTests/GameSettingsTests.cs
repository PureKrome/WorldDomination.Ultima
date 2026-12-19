using System.Text.Json;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GameSettingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("game-settings-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void TryParse_DisplayAndAudioOptions_AreRead()
    {
        // Act.
        var settings = GameSettings.TryParse("""{ "windowSize": "3x", "fullscreen": true, "scaling": "integer", "aspect": "square", "volume": 25, "mute": true }""");

        // Assert.
        settings.ShouldNotBeNull();
        settings.WindowSize.ShouldBe("3x");
        settings.Fullscreen.ShouldBe(true);
        settings.Scaling.ShouldBe("integer");
        settings.Aspect.ShouldBe("square");
        settings.Volume.ShouldBe(25);
        settings.Mute.ShouldBe(true);
    }

    [Fact]
    public void TryParse_OldFileWithoutTheNewOptions_LeavesThemNull()
    {
        // Act.
        var settings = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        settings.ShouldNotBeNull();
        (settings.WindowSize, settings.Fullscreen, settings.Scaling, settings.Aspect, settings.Volume, settings.Mute).ShouldBe((null, null, null, null, null, null));
    }

    [Fact]
    public void TryParse_NotebookOptions_AreReadAndDefaultToNull()
    {
        // Act.
        var on = GameSettings.TryParse("""{ "dungeonMap": true, "questLog": false }""");
        var old = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        on.ShouldNotBeNull();
        (on.DungeonMap, on.QuestLog).ShouldBe((true, false));
        old.ShouldNotBeNull();
        (old.DungeonMap, old.QuestLog).ShouldBe((null, null));
    }

    [Fact]
    public void TryParse_CreationInfo_IsReadAndDefaultsToNull()
    {
        // Act.
        var on = GameSettings.TryParse("""{ "creationInfo": true }""");
        var old = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        on.ShouldNotBeNull();
        on.CreationInfo.ShouldBe(true);
        old.ShouldNotBeNull();
        old.CreationInfo.ShouldBeNull();
    }

    private string SettingsPath => Path.Combine(_root, "data", "settings.json");

    private string Folder(string name) => Path.GetFullPath(Path.Combine(_root, name));

    [Fact]
    public void Resolve_Windows_UsesDocumentsGames()
    {
        // Arrange.
        string documents = Folder("Documents");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Windows, documents, Folder("home"), null));

        // Assert.
        path.ShouldBe(Path.Combine(documents, "Games", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Fact]
    public void Resolve_LinuxWithXdgConfigHome_UsesIt()
    {
        // Arrange.
        string xdg = Folder("xdg");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Linux, null, Folder("home"), xdg));

        // Assert.
        path.ShouldBe(Path.Combine(xdg, "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/config")]
    public void Resolve_LinuxWithoutUsableXdgConfigHome_UsesHomeDotConfig(string? xdg)
    {
        // Arrange.
        string home = Folder("home");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Linux, null, home, xdg));

        // Assert.
        path.ShouldBe(Path.Combine(home, ".config", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Fact]
    public void Resolve_MacOs_UsesApplicationSupport()
    {
        // Arrange.
        string home = Folder("home");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.MacOs, null, home, null));

        // Assert.
        path.ShouldBe(Path.Combine(home, "Library", "Application Support", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Fact]
    public void ResolveRoot_Windows_IsDocumentsGamesAndTheGamePathLivesUnderIt()
    {
        // Arrange.
        string documents = Folder("Documents");
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, documents, null, null);

        // Act.
        string? root = SettingsLocation.ResolveRoot(environment);

        // Assert.
        root.ShouldBe(Path.Combine(documents, "Games"));
        SettingsLocation.Resolve(environment).ShouldStartWith(root!);
    }

    [Theory]
    [InlineData(SettingsPlatform.Windows)]
    [InlineData(SettingsPlatform.Linux)]
    [InlineData(SettingsPlatform.MacOs)]
    public void Resolve_NoUsableFolders_ReturnsNull(SettingsPlatform platform) =>
        SettingsLocation.Resolve(new(platform, "", null, null)).ShouldBeNull();

    [Fact]
    public void Current_ReturnsTheRunningPlatform()
    {
        // Arrange and act.
        var environment = SettingsEnvironment.Current();

        // Assert.
        environment.Platform.ShouldBe(
            OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux);
    }

    [Fact]
    public void FirstRun_NoFile_UsesTheDefaultAndCreatesNothing()
    {
        // Arrange.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("steam"), GameDirectorySource.Default));
        service.LoadFailed.ShouldBeFalse();
        Directory.GetFileSystemEntries(_root).ShouldBeEmpty();
    }

    [Fact]
    public void ResolveGameDirectory_SettingsFileWinsOverDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("saved"), GameDirectorySource.Settings));
    }

    [Fact]
    public void ResolveGameDirectory_CommandLineWinsOverSettingsAndDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(Folder("cli"), Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("cli"), GameDirectorySource.CommandLine));
    }

    [Fact]
    public void ResolveGameDirectory_BlankSettingsValue_UsesTheDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json("") }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.Source.ShouldBe(GameDirectorySource.Default);
    }

    [Fact]
    public void FileSettingsStore_ReadsTheFile_AndNeverChangesIt()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        string text = Json(Folder("saved"));
        File.WriteAllText(SettingsPath, text);

        // Act.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);
        service.ResolveGameDirectory(Folder("cli"), Folder("steam"));

        // Assert.
        service.Settings.GameDirectory.ShouldBe(Folder("saved"));
        File.ReadAllText(SettingsPath).ShouldBe(text);
        Directory.GetFileSystemEntries(Path.GetDirectoryName(SettingsPath)!).Length.ShouldBe(1);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("")]
    public void CorruptFile_FallsBackToDefaults(string text)
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = text }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        resolved.Source.ShouldBe(GameDirectorySource.Default);
    }

    [Theory]
    [InlineData("relative\\folder")]
    [InlineData("C:\\bad\0path")]
    public void UnusableGameDirectory_CountsAsCorruptAndFallsBackToDefaults(string directory)
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(directory) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("steam"), GameDirectorySource.Default));
    }

    [Fact]
    public void CorruptFileOnDisk_IsLeftInPlace()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, "{ not json");

        // Act.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        File.ReadAllText(SettingsPath).ShouldBe("{ not json");
    }

    [Fact]
    public void UnreadableFile_FallsBackToDefaults()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { ReadError = new UnauthorizedAccessException("denied") }, SettingsPath);

        // Act and assert.
        service.LoadFailed.ShouldBeTrue();
        service.ResolveGameDirectory(null, Folder("steam")).Source.ShouldBe(GameDirectorySource.Default);
    }

    [Fact]
    public void HandWrittenFile_IsForgiving()
    {
        // Arrange.
        string gameDirectory = Folder("Ultima I");
        string text = $$"""
            {
              // my copy
              "GameDirectory": {{JsonSerializer.Serialize(gameDirectory)}},
              "futureOption": 3,
            }
            """;

        // Act.
        var service = new GameSettingsService(new FakeStore { Text = text }, SettingsPath);

        // Assert.
        service.LoadFailed.ShouldBeFalse();
        service.Settings.GameDirectory.ShouldBe(gameDirectory);
    }

    [Fact]
    public void NoSettingsPath_UsesDefaults()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, null);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.Source.ShouldBe(GameDirectorySource.Default);
        service.LoadFailed.ShouldBeFalse();
    }

    private static string Json(string directory) => $$"""{"gameDirectory": {{System.Text.Json.JsonSerializer.Serialize(directory)}}}""";

    private sealed class FakeStore : ISettingsStore
    {
        public string? Text { get; init; }
        public Exception? ReadError { get; init; }

        public string? Read(string path) => ReadError is null ? Text : throw ReadError;
    }
}
