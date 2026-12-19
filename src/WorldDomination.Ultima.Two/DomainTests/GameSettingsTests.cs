using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameSettingsTests
{
    private static readonly string Full = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "u2-game"));

    private sealed class FakeStore(string? text, Exception? failure = null) : ISettingsStore
    {
        public string? Read(string path) => failure is null ? text : throw failure;
    }

    private static GameSettingsService Service(string? text, string? path = "settings.json", Exception? failure = null) =>
        new(new FakeStore(text, failure), path);

    [Fact]
    public void TryParse_CommentsCaseAndTrailingCommas_AreAccepted()
    {
        // Arrange.
        string json = "{ // mine\n \"GameDirectory\": \"x\", \"video\": \"cga\", }";

        // Act.
        var settings = GameSettings.TryParse(json);

        // Assert.
        settings.ShouldNotBeNull().GameDirectory.ShouldBe("x");
        settings.Video.ShouldBe("cga");
    }

    [Fact]
    public void TryParse_NotJson_ReturnsNull()
    {
        // Arrange and act.
        var settings = GameSettings.TryParse("{ nope");

        // Assert.
        settings.ShouldBeNull();
    }

    [Fact]
    public void ToJson_RoundTrips()
    {
        // Arrange.
        var settings = new GameSettings { GameDirectory = Full, Video = "cga" };

        // Act.
        var parsed = GameSettings.TryParse(settings.ToJson());

        // Assert.
        parsed.ShouldBe(settings);
    }

    [Fact]
    public void Service_NoPathOrNoFile_UsesDefaultsWithoutFailure()
    {
        // Arrange and act.
        var noPath = Service("""{"video":"ega"}""", path: null);
        var noFile = Service(null);

        // Assert.
        noPath.LoadFailed.ShouldBeFalse();
        noPath.Video.ShouldBe(DisplayAdapter.Cga);
        noFile.LoadFailed.ShouldBeFalse();
        noFile.Settings.GameDirectory.ShouldBeNull();
    }

    [Theory]
    [InlineData("{ nope")]
    [InlineData("""{"gameDirectory":"relative/path"}""")]
    [InlineData("""{"gameDirectory":"bad\u0000path"}""")]
    [InlineData("""{"video":"ega"}""")]
    public void Service_CorruptSettings_FallBackToDefaultsAndFlagIt(string text)
    {
        // Arrange and act.
        var service = Service(text);

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        service.Settings.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Service_ReadFailure_FallsBackToDefaultsAndFlagsIt()
    {
        // Arrange and act.
        var service = Service("{}", failure: new IOException("locked"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
    }

    [Fact]
    public void Service_ValidSettings_AreUsed()
    {
        // Arrange and act.
        var service = Service($$"""{"gameDirectory":{{System.Text.Json.JsonSerializer.Serialize(Full)}},"video":"CGA"}""");

        // Assert.
        service.LoadFailed.ShouldBeFalse();
        service.Video.ShouldBe(DisplayAdapter.Cga);
        service.Settings.GameDirectory.ShouldBe(Full);
    }

    [Fact]
    public void ResolveGameDirectory_Precedence_CommandLineThenSettingsThenDefault()
    {
        // Arrange.
        string fromSettings = Path.Combine(Full, "settings");
        string json = System.Text.Json.JsonSerializer.Serialize(new GameSettings { GameDirectory = fromSettings });
        string fromCommand = Path.Combine(Full, "command");
        bool defaultCalled = false;
        string DefaultDirectory()
        {
            defaultCalled = true;
            return Path.Combine(Full, "default");
        }

        // Act.
        var command = Service(json).ResolveGameDirectory(fromCommand, DefaultDirectory);
        var settings = Service(json).ResolveGameDirectory(" ", DefaultDirectory);
        bool calledBeforeDefault = defaultCalled;
        var fallback = Service(null).ResolveGameDirectory(null, DefaultDirectory);

        // Assert.
        command.ShouldBe(new ResolvedGameDirectory(fromCommand, GameDirectorySource.CommandLine));
        settings.ShouldBe(new ResolvedGameDirectory(fromSettings, GameDirectorySource.Settings));
        calledBeforeDefault.ShouldBeFalse();
        fallback.ShouldBe(new ResolvedGameDirectory(Path.Combine(Full, "default"), GameDirectorySource.Default));
    }

    [Fact]
    public void FileSettingsStore_MissingAndPresentFile_ReadsNullOrText()
    {
        // Arrange.
        using var folder = new TempFolder();
        string path = folder.Combine("settings.json");
        var store = new FileSettingsStore();

        // Act.
        string? missing = store.Read(path);
        File.WriteAllText(path, "{}");
        string? present = store.Read(path);

        // Assert.
        missing.ShouldBeNull();
        present.ShouldBe("{}");
    }

    [Fact]
    public void DisplayAdapters_NamesAndParsing_AreCgaOnly()
    {
        // Arrange and act.
        bool cga = DisplayAdapters.TryParse(" Cga ", out var adapter);
        bool ega = DisplayAdapters.TryParse("ega", out _);
        bool blank = DisplayAdapters.TryParse(null, out _);

        // Assert.
        cga.ShouldBeTrue();
        adapter.ShouldBe(DisplayAdapter.Cga);
        ega.ShouldBeFalse();
        blank.ShouldBeFalse();
        DisplayAdapters.NameOf(DisplayAdapter.Cga).ShouldBe("cga");
        DisplayAdapters.Supported.ShouldBe([DisplayAdapter.Cga]);
        Should.Throw<ArgumentOutOfRangeException>(() => DisplayAdapters.NameOf((DisplayAdapter)99));
    }
}
