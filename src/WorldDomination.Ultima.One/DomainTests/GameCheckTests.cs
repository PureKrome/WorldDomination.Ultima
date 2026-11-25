using System.Text.Json;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GameCheckTests : IDisposable
{
    private sealed class FakeStore(string? text) : ISettingsStore
    {
        public string? Read(string path) => text;
    }

    private readonly string _root = Directory.CreateTempSubdirectory("game-check-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Folder(string name) => Path.GetFullPath(Path.Combine(_root, name));

    private string Populate(string name)
    {
        string directory = Directory.CreateDirectory(Folder(name)).FullName;
        foreach (string exe in ProofOfPurchase.RequiredExecutables)
        {
            File.WriteAllBytes(Path.Combine(directory, exe), [0]);
        }

        foreach (var (file, size) in GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(Path.Combine(directory, file), new byte[size]);
        }

        return directory;
    }

    private GameCheckResult Run(string? commandLine, string? settingsText = null) =>
        GameCheck.Run(new GameSettingsService(new FakeStore(settingsText), "settings.json"), commandLine, Folder("default"), Folder("saves"), "settings.json");

    [Fact]
    public void Run_CompleteFolder_IsReady()
    {
        // Arrange.
        string directory = Populate("game");

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeTrue();
        result.ExitCode.ShouldBe(0);
        result.MissingExecutables.ShouldBeEmpty();
        result.Files.ShouldBeEmpty();
        result.GameDirectory.ShouldBe(directory);
        result.SaveDirectory.ShouldBe(Folder("saves"));
    }

    [Fact]
    public void Run_MissingExecutable_IsNotReadyAndNamesIt()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "SPACE.EXE"));

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.ExitCode.ShouldBe(1);
        result.MissingExecutables.ShouldBe(["SPACE.EXE"]);
        result.Files.ShouldBeEmpty();
    }

    [Fact]
    public void Run_MissingAndTooShortFiles_AreListedWithSizes()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "MAP.BIN"));
        File.WriteAllBytes(Path.Combine(directory, "NIF.BIN"), new byte[3]);

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.Files.Count.ShouldBe(2);
        var map = result.Files.Single(file => file.Name == "MAP.BIN");
        map.State.ShouldBe(GameFileState.Missing);
        map.Size.ShouldBe(0);
        map.MinimumSize.ShouldBeGreaterThan(0);
        var nif = result.Files.Single(file => file.Name == "NIF.BIN");
        nif.State.ShouldBe(GameFileState.TooShort);
        nif.Size.ShouldBe(3);
    }

    [Fact]
    public void Run_AmbiguousCaseDuplicates_ReportsTheErrorInsteadOfThrowing()
    {
        // Arrange.
        string directory = Folder("game");
        var resolver = new GameFileResolver(_ => [Path.Combine(directory, "OUT.EXE"), Path.Combine(directory, "out.exe")]);
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act.
        var result = GameCheck.Run(settings, directory, () => Folder("default"), Folder("saves"), "settings.json", resolver);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.ExitCode.ShouldBe(1);
        result.Error.ShouldNotBeNull().ShouldContain("ambiguous file name");
        result.MissingExecutables.ShouldBeEmpty();
        result.Files.ShouldBeEmpty();
        result.GameDirectory.ShouldBe(directory);
        result.ToJson().ShouldContain("\"error\":");
    }

    [Fact]
    public void Run_CommandLineFolder_NeverEvaluatesTheDefault()
    {
        // Arrange.
        string directory = Populate("game");
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act.
        var result = GameCheck.Run(settings, directory, () => throw new IOException("no default"), Folder("saves"), "settings.json");

        // Assert.
        result.Ready.ShouldBeTrue();
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Run_NoFolderAnywhere_EvaluatesTheDefaultAndItsFailureShows()
    {
        // Arrange.
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act and assert.
        Should.Throw<IOException>(() => GameCheck.Run(settings, null, () => throw new IOException("no default"), Folder("saves"), "settings.json"));
    }

    [Fact]
    public void Run_MissingFolder_ReportsEverythingMissing()
    {
        // Act.
        var result = Run(Folder("nowhere"));

        // Assert.
        result.Ready.ShouldBeFalse();
        result.MissingExecutables.ShouldBe(ProofOfPurchase.RequiredExecutables);
        result.Files.Count.ShouldBe(GameFileInspection.RequiredFiles().Count);
    }

    [Fact]
    public void Run_CommandLineFolder_WinsOverSettings()
    {
        // Act.
        var result = Run(Populate("cli"), $$"""{"gameDirectory": "{{Folder("saved").Replace("\\", "/")}}"}""");

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.CommandLine);
        result.GameDirectory.ShouldBe(Folder("cli"));
    }

    [Fact]
    public void Run_SettingsFolder_IsUsedWithoutCommandLine()
    {
        // Arrange.
        string saved = Populate("saved");

        // Act.
        var result = Run(null, $$"""{"gameDirectory": "{{saved.Replace("\\", "/")}}"}""");

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Settings);
        result.GameDirectory.ShouldBe(saved);
        result.Ready.ShouldBeTrue();
    }

    [Fact]
    public void Run_NothingElse_UsesTheDefaultFolder()
    {
        // Arrange.
        string fallback = Populate("default");

        // Act.
        var result = Run(null);

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Default);
        result.GameDirectory.ShouldBe(fallback);
        result.Ready.ShouldBeTrue();
    }

    [Fact]
    public void ToJson_HasTheDocumentedShape()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "MAP.BIN"));
        File.Delete(Path.Combine(directory, "OUT.EXE"));

        // Act.
        using var document = JsonDocument.Parse(Run(directory).ToJson());
        var root = document.RootElement;

        // Assert.
        root.EnumerateObject().Select(property => property.Name).ShouldBe(
            ["schemaVersion", "game", "ready", "gameDirectory", "gameDirectorySource", "saveDirectory", "settingsPath", "missingExecutables", "files"]);
        root.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        root.GetProperty("game").GetString().ShouldBe("ultima1");
        root.GetProperty("ready").GetBoolean().ShouldBeFalse();
        root.GetProperty("gameDirectorySource").GetString().ShouldBe("commandLine");
        root.GetProperty("settingsPath").GetString().ShouldBe("settings.json");
        root.GetProperty("missingExecutables").EnumerateArray().Select(item => item.GetString()).ShouldBe(["OUT.EXE"]);
        var file = root.GetProperty("files").EnumerateArray().Single();
        file.EnumerateObject().Select(property => property.Name).ShouldBe(["name", "state", "size", "minimumSize"]);
        file.GetProperty("name").GetString().ShouldBe("MAP.BIN");
        file.GetProperty("state").GetString().ShouldBe("missing");
    }

    [Fact]
    public void ToJson_NoSettingsPathAndTooShortFile_UsesNullAndTooShort()
    {
        // Arrange.
        string directory = Populate("game");
        File.WriteAllBytes(Path.Combine(directory, "MAP.BIN"), new byte[1]);
        var result = GameCheck.Run(new GameSettingsService(new FakeStore(null), null), directory, Folder("default"), Folder("saves"), null);

        // Act.
        using var document = JsonDocument.Parse(result.ToJson());

        // Assert.
        document.RootElement.GetProperty("settingsPath").ValueKind.ShouldBe(JsonValueKind.Null);
        document.RootElement.GetProperty("files")[0].GetProperty("state").GetString().ShouldBe("tooShort");
    }
}
