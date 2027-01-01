using static WorldDomination.Ultima.Launcher.DomainTests.Games.GameStatusTests.GameStatusFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.GameStatusTests;

public sealed class FromTests
{
    [Fact]
    public void From_GivenAReadyReport_ShouldReturnReadyAndCanStart()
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
    public void From_GivenAReadyReport_ShouldKeepTheReportForTheCharacterEditor()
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
    public void From_GivenAReportWithAnError_ShouldShowTheProblemInTheDetails()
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
    public void From_GivenANotReadyReport_ShouldListEveryMissingThing()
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
    public void From_GivenNoLauncherFolder_ShouldUseTheGamesOwnSource(string source, string expected)
    {
        // Arrange.
        string json = CheckJson.Ready.Replace("commandLine", source, StringComparison.Ordinal);
        var result = GameCheckParser.Parse(new CommandResult(0, json, string.Empty));

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Details[1].ShouldBe($"Game folder: G ({expected})");
    }

    [Fact]
    public void From_GivenAFailure_ShouldReturnCannotCheckWithReasonAndPaths()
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
    public void From_GivenAFailureWithoutAFolder_ShouldOmitTheFolderLine()
    {
        // Arrange.
        var result = new CheckResult.Failure("It broke.");

        // Act.
        var status = GameStatus.From(result, null, Port);

        // Assert.
        status.Details.ShouldBe(["It broke.", "Port program: game.exe (beside the launcher)"]);
    }
}
