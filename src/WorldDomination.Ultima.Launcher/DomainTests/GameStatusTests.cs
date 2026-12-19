using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class GameStatusTests
{
    private static readonly PortProgram Port = new("game.exe", PortSource.BesideLauncher);

    [Fact]
    public void From_ReadyReport_ReturnsReadyAndCanStart()
    {
        // Arrange.
        var result = GameCheckParser.Parse(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = GameStatus.From(result, new GameFolder("G", FolderSource.Steam), Port);

        // Assert.
        status.Kind.ShouldBe(StatusKind.Ready);
        status.Summary.ShouldBe("Ready");
        status.CanStart.ShouldBeTrue();
        status.Details.ShouldBe(["Port program: game.exe (beside the launcher)", "Game folder: G (found in Steam)", "Save folder: S", "Settings file: P"]);
    }

    [Fact]
    public void From_ReadyReport_KeepsTheReportForTheCharacterEditor()
    {
        // Arrange.
        var result = GameCheckParser.Parse(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Report.ShouldNotBeNull();
        status.Report.SaveDirectory.ShouldBe("S");
        GameStatus.PortNotFound(null, Port).Report.ShouldBeNull();
    }

    [Fact]
    public void From_ReportWithError_ShowsTheProblemInTheDetails()
    {
        // Arrange.
        var result = GameCheckParser.Parse(new CommandResult(1, CheckJson.Ambiguous, string.Empty));

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Kind.ShouldBe(StatusKind.NotFound);
        status.Details.ShouldContain("Problem: OUT.EXE: ambiguous file name.");
    }

    [Fact]
    public void From_NotReadyReport_ListsEveryMissingThing()
    {
        // Arrange.
        var result = GameCheckParser.Parse(new CommandResult(1, CheckJson.NotReady, string.Empty));

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Kind.ShouldBe(StatusKind.NotFound);
        status.Summary.ShouldBe("Not Found");
        status.CanStart.ShouldBeFalse();
        status.Details.ShouldBe(
        [
            "Port program: game.exe (beside the launcher)",
            "Game folder: G (game default)",
            "Save folder: S",
            "Settings file: none (no per-user folder on this system)",
            "Missing programs: ULTIMA.EXE",
            "Missing: A.BIN",
            "Too short: B.BIN (4 of at least 10 bytes)"
        ]);
        status.DetailsText.ShouldContain("Missing programs: ULTIMA.EXE");
    }

    [Theory]
    [InlineData("commandLine", "from the command line")]
    [InlineData("settings", "from the game's settings file")]
    [InlineData("default", "game default")]
    public void From_NoLauncherFolder_UsesTheGamesOwnSource(string source, string expected)
    {
        // Arrange.
        string json = CheckJson.Ready.Replace("commandLine", source, StringComparison.Ordinal);
        var result = GameCheckParser.Parse(new CommandResult(0, json, string.Empty));

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Details[1].ShouldBe($"Game folder: G ({expected})");
    }

    [Theory]
    [InlineData(FolderSource.Chosen, "chosen in Settings")]
    [InlineData(FolderSource.Steam, "found in Steam")]
    [InlineData(FolderSource.Gog, "found in GOG")]
    public void SourceText_EachSource_ReturnsPlayerWording(FolderSource source, string expected)
    {
        // Arrange.
        var folder = new GameFolder("G", source);

        // Act.
        string text = folder.SourceText;

        // Assert.
        text.ShouldBe(expected);
    }

    [Fact]
    public void From_Failure_ReturnsCannotCheckWithReasonAndPaths()
    {
        // Arrange.
        var result = new CheckResult.Failure("It broke.");

        // Act.
        var status = GameStatus.From(result, new GameFolder("G", FolderSource.Gog), Port);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
        status.Summary.ShouldBe("Cannot check");
        status.CanStart.ShouldBeFalse();
        status.Details.ShouldBe(["It broke.", "Port program: game.exe (beside the launcher)", "Game folder: G (found in GOG)"]);
    }

    [Fact]
    public void From_FailureWithoutFolder_OmitsFolderLine()
    {
        // Arrange.
        var result = new CheckResult.Failure("It broke.");

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Details.ShouldBe(["It broke.", "Port program: game.exe (beside the launcher)"]);
    }

    [Fact]
    public void ComingSoon_Status_CannotStartAndHasNoDetails()
    {
        // Arrange and act.
        var status = GameStatus.ComingSoon;

        // Assert.
        status.Summary.ShouldBe("Coming Soon");
        status.CanStart.ShouldBeFalse();
        status.Details.ShouldBeEmpty();
    }

    [Fact]
    public void Games_Catalog_ListsOnlyUltimaOneAsPlayable()
    {
        // Arrange and act.
        var games = GameCatalog.Games;

        // Assert.
        games.Select(game => game.Title).ShouldBe(
        [
            "Ultima I: The First Age of Darkness",
            "Ultima I Multiplayer",
            "Ultima II: The Revenge of the Enchantress",
            "Ultima III: Exodus",
            "Ultima IV: Quest of the Avatar"
        ]);
        games.Where(game => game.IsPlayable).Select(game => game.Id).ShouldBe([GameCatalog.UltimaOneId]);
        games.Single(game => game.Id == GameCatalog.UltimaTwoId).IsPlayable.ShouldBeFalse();
    }
}
