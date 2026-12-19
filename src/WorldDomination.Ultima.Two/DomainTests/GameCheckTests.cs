using System.Text.Json;
using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameCheckTests
{
    private sealed class NoSettings : ISettingsStore
    {
        public string? Read(string path) => null;
    }

    private static GameCheckResult Run(string? commandLine, IGameFileResolver? resolver = null) =>
        GameCheck.Run(
            new GameSettingsService(new NoSettings(), "settings.json"),
            commandLine,
            () => Path.GetFullPath("u2-default"),
            "saves",
            "settings.json",
            resolver);

    [Fact]
    public void Run_CompleteFolder_IsReadyWithExitCodeZero()
    {
        // Arrange.
        using var folder = new TempFolder();
        folder.WriteCompleteGame();

        // Act.
        var result = Run(folder.Path);

        // Assert.
        result.Ready.ShouldBeTrue();
        result.ExitCode.ShouldBe(0);
        result.Game.ShouldBe("ultima2");
        result.GameDirectorySource.ShouldBe(GameDirectorySource.CommandLine);
        result.MissingExecutables.ShouldBeEmpty();
        result.Files.ShouldBeEmpty();
    }

    [Fact]
    public void Run_EmptyFolder_ReportsExecutableAndEveryFileWithExitCodeOne()
    {
        // Arrange.
        using var folder = new TempFolder();

        // Act.
        var result = Run(folder.Path);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.ExitCode.ShouldBe(1);
        result.MissingExecutables.ShouldBe(["ULTIMAII.EXE"]);
        result.Files.Count.ShouldBe(GameFileInspection.RequiredFiles().Count);
        result.Files.ShouldAllBe(file => file.State == GameFileState.Missing);
    }

    [Fact]
    public void Run_NoFolderGiven_UsesTheDefaultFolder()
    {
        // Arrange and act.
        var result = Run(null, new GameFileResolver(_ => []));

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Default);
        result.GameDirectory.ShouldBe(Path.GetFullPath("u2-default"));
    }

    [Fact]
    public void Run_AmbiguousNames_ReportsTheProblemInsteadOfThrowing()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["ULTIMAII.EXE", "ultimaii.exe"]);

        // Act.
        var result = Run("anywhere", resolver);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.Error.ShouldNotBeNull().ShouldContain("ambiguous");
    }

    [Fact]
    public void ToJson_Result_UsesTheSharedCheckShape()
    {
        // Arrange.
        using var folder = new TempFolder();
        File.WriteAllBytes(folder.Combine("PLAYER"), new byte[3]);

        // Act.
        using var document = JsonDocument.Parse(Run(folder.Path).ToJson());
        var root = document.RootElement;

        // Assert.
        root.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        root.GetProperty("game").GetString().ShouldBe("ultima2");
        root.GetProperty("ready").GetBoolean().ShouldBeFalse();
        root.GetProperty("gameDirectorySource").GetString().ShouldBe("commandLine");
        root.GetProperty("saveDirectory").GetString().ShouldBe("saves");
        root.GetProperty("missingExecutables")[0].GetString().ShouldBe("ULTIMAII.EXE");
        root.TryGetProperty("error", out _).ShouldBeFalse();
        var player = root.GetProperty("files").EnumerateArray().Single(file => file.GetProperty("name").GetString() == "PLAYER");
        player.GetProperty("state").GetString().ShouldBe("tooShort");
        player.GetProperty("size").GetInt64().ShouldBe(3);
        player.GetProperty("minimumSize").GetInt32().ShouldBe(0x100);
    }
}
