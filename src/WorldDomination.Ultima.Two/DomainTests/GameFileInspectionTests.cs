using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameFileInspectionTests
{
    [Fact]
    public void RequiredFiles_Cga_ListsPicturesPlayerAndMonstersWithReadSizes()
    {
        // Arrange and act.
        var files = GameFileInspection.RequiredFiles(DisplayAdapter.Cga);

        // Assert.
        files.ShouldBe(
        [
            ("PICDRA", 0x4000), ("PICOUT", 0x4000), ("PICTWN", 0x4000), ("PICDNG", 0x4000), ("PICSPA", 0x4000), ("PICMIN", 0x4000),
            ("PLAYER", 0x100), ("MONSTERS", 0x800)
        ]);
    }

    [Fact]
    public void RequiredFiles_UnknownAdapter_Throws()
    {
        // Arrange and act.
        var exception = Record.Exception(() => GameFileInspection.RequiredFiles((DisplayAdapter)99));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RequiredFiles_AllAdapters_MatchesCga()
    {
        // Arrange and act.
        var all = GameFileInspection.RequiredFiles();

        // Assert.
        all.ShouldBe(GameFileInspection.RequiredFiles(DisplayAdapter.Cga), ignoreOrder: true);
    }

    [Fact]
    public void Inspect_CompleteFolder_IsOk()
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
    public void Inspect_ShippedTailAndLowerCaseNames_AreAccepted()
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
    public void Inspect_MissingAndShortFiles_AreReported()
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
    public void Inspect_BlankFolder_Throws()
    {
        // Arrange and act.
        var exception = Record.Exception(() => GameFileInspection.Inspect(" "));

        // Assert.
        exception.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void Inspect_DuplicateByCase_Throws()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["PLAYER", "player"]);

        // Act.
        var exception = Record.Exception(() => GameFileInspection.Inspect("any", resolver));

        // Assert.
        exception.ShouldBeOfType<AmbiguousGameFileException>().Candidates.ShouldBe(["PLAYER", "player"]);
    }
}
