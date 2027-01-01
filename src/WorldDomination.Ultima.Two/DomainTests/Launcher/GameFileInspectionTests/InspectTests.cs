namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameFileInspectionTests;

public sealed class InspectTests
{
    [Fact]
    public void Inspect_GivenACompleteFolder_ShouldBeOk()
    {
        // Arrange.
        using var folder = new TempFolder();
        folder.WriteCompleteGame();

        // Act.
        var report = GameFileInspection.Inspect(folder.Path);

        // Assert.
        report.IsOk.ShouldBeTrue();
        report.Problems.ShouldBeEmpty();
        report.ToMessage().ShouldBe("All game files were found.");
    }

    [Fact]
    public void Inspect_GivenTheShippedTailAndLowerCaseNames_ShouldAcceptThem()
    {
        // Arrange.
        using var folder = new TempFolder();
        foreach (var (name, size) in GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(folder.Combine(name.ToLowerInvariant()), new byte[size + 0x80]);
        }

        // Act.
        var report = GameFileInspection.Inspect(folder.Path);

        // Assert.
        report.IsOk.ShouldBeTrue();
    }

    [Fact]
    public void Inspect_GivenMissingAndShortFiles_ShouldReportThem()
    {
        // Arrange.
        using var folder = new TempFolder();
        folder.WriteCompleteGame();
        File.Delete(folder.Combine("MONSTERS"));
        File.WriteAllBytes(folder.Combine("PLAYER"), new byte[0xff]);

        // Act.
        var report = GameFileInspection.Inspect(folder.Path);

        // Assert.
        report.IsOk.ShouldBeFalse();
        report.Problems.Select(file => (file.Name, file.State, file.ActualSize)).ShouldBe(
            [("PLAYER", GameFileState.TooShort, 0xff), ("MONSTERS", GameFileState.Missing, 0)],
            ignoreOrder: true);
        string message = report.ToMessage();
        message.ShouldContain("MONSTERS: missing");
        message.ShouldContain("PLAYER: too short (255 bytes, needs at least 256)");
        message.ShouldContain(folder.Path);
    }

    [Fact]
    public void Inspect_GivenABlankFolder_ShouldThrow()
    {
        // Arrange and act.
        var exception = Record.Exception(() => GameFileInspection.Inspect(" "));

        // Assert.
        exception.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void Inspect_GivenADuplicateByCase_ShouldThrow()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["PLAYER", "player"]);

        // Act.
        var exception = Record.Exception(() => GameFileInspection.Inspect("any", resolver));

        // Assert.
        exception.ShouldBeOfType<AmbiguousGameFileException>().Candidates.ShouldBe(["PLAYER", "player"]);
    }
}
