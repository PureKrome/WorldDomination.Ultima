namespace WorldDomination.Ultima.Launcher.DomainTests.Games.GameCheckParserTests;

public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenReadyJsonWithExitZero_ShouldReturnAReadyReport()
    {
        // Arrange.
        var result = new CommandResult(0, CheckJson.Ready, string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        var report = parsed.ShouldBeOfType<CheckResult.Success>().Report;
        report.Ready.ShouldBeTrue();
        report.GameDirectory.ShouldBe("G");
        report.GameDirectorySource.ShouldBe("commandLine");
        report.SaveDirectory.ShouldBe("S");
        report.SettingsPath.ShouldBe("P");
        report.MissingExecutables.ShouldBeEmpty();
        report.Files.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_GivenNotReadyJsonWithExitOne_ShouldReturnMissingAndShortFiles()
    {
        // Arrange.
        var result = new CommandResult(1, CheckJson.NotReady, string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        var report = parsed.ShouldBeOfType<CheckResult.Success>().Report;
        report.Ready.ShouldBeFalse();
        report.SettingsPath.ShouldBeNull();
        report.MissingExecutables.ShouldBe(["ULTIMA.EXE"]);
        report.Files.ShouldBe([new GameCheckFile("A.BIN", "missing", 0, 10), new GameCheckFile("B.BIN", "tooShort", 4, 10)]);
    }

    [Fact]
    public void Parse_GivenAnErrorProperty_ShouldKeepItOnTheReport()
    {
        // Arrange.
        var result = new CommandResult(1, CheckJson.Ambiguous, string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        var report = parsed.ShouldBeOfType<CheckResult.Success>().Report;
        report.Ready.ShouldBeFalse();
        report.Error.ShouldBe("OUT.EXE: ambiguous file name.");
    }

    [Fact]
    public void Parse_GivenNoErrorProperty_ShouldLeaveErrorNull() =>
        GameCheckParser.Parse(new CommandResult(0, CheckJson.Ready, string.Empty)).ShouldBeOfType<CheckResult.Success>().Report.Error.ShouldBeNull();

    [Fact]
    public void Parse_GivenExitCodeTwo_ShouldReturnFailureWithStandardError()
    {
        // Arrange.
        var result = new CommandResult(2, string.Empty, "--game-dir requires a value.\n");

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        parsed.ShouldBeOfType<CheckResult.Failure>().Reason.ShouldBe("The game stopped with exit code 2: --game-dir requires a value.");
    }

    [Fact]
    public void Parse_GivenExitCodeThreeWithoutAnError_ShouldReturnFailureWithoutDetail()
    {
        // Arrange.
        var result = new CommandResult(3, string.Empty, "  ");

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        parsed.ShouldBeOfType<CheckResult.Failure>().Reason.ShouldBe("The game stopped with exit code 3");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{\"schemaVersion\":1,")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":1,\"ready\":true}")]
    public void Parse_GivenGarbledOutput_ShouldReturnFailure(string output)
    {
        // Arrange.
        var result = new CommandResult(0, output, string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        parsed.ShouldBeOfType<CheckResult.Failure>().Reason.ShouldBe("The game printed a check result that could not be read.");
    }

    [Fact]
    public void Parse_GivenAnUnknownSchemaVersion_ShouldReturnFailure()
    {
        // Arrange.
        var result = new CommandResult(0, CheckJson.Ready.Replace("\"schemaVersion\":1", "\"schemaVersion\":2", StringComparison.Ordinal), string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        parsed.ShouldBeOfType<CheckResult.Failure>().Reason.ShouldContain("schema version 2");
    }

    [Fact]
    public void Parse_GivenTheReadyFlagDisagreesWithTheExitCode_ShouldReturnFailure()
    {
        // Arrange.
        var result = new CommandResult(1, CheckJson.Ready, string.Empty);

        // Act.
        var parsed = GameCheckParser.Parse(result);

        // Assert.
        parsed.ShouldBeOfType<CheckResult.Failure>().Reason.ShouldContain("disagrees");
    }

    [Fact]
    public void Parse_GivenNullEntriesInTheLists_ShouldSkipThem()
    {
        // Arrange.
        string json = CheckJson.NotReady
            .Replace("[\"ULTIMA.EXE\"]", "[\"ULTIMA.EXE\", null]", StringComparison.Ordinal)
            .Replace("\"files\": [", "\"files\": [ { \"state\": \"missing\" },", StringComparison.Ordinal);

        // Act.
        var parsed = GameCheckParser.Parse(new CommandResult(1, json, string.Empty));

        // Assert.
        var report = parsed.ShouldBeOfType<CheckResult.Success>().Report;
        report.MissingExecutables.ShouldBe(["ULTIMA.EXE"]);
        report.Files.Count.ShouldBe(2);
    }

    [Fact]
    public void Parse_GivenMissingLists_ShouldReturnEmptyLists()
    {
        // Arrange.
        const string json = """
            {"schemaVersion":1,"ready":true,"gameDirectory":"G","gameDirectorySource":"default","saveDirectory":"S"}
            """;

        // Act.
        var parsed = GameCheckParser.Parse(new CommandResult(0, json, string.Empty));

        // Assert.
        var report = parsed.ShouldBeOfType<CheckResult.Success>().Report;
        report.MissingExecutables.ShouldBeEmpty();
        report.Files.ShouldBeEmpty();
        report.SettingsPath.ShouldBeNull();
    }
}
