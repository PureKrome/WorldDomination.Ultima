using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GameFileInspectionTests : IDisposable
{
    private static readonly string[] Shared = ["MAP.BIN", "TCD.BIN", "NIF.BIN"];
    private readonly string _directory = Directory.CreateTempSubdirectory("game-files-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static string[] AdapterFiles(string prefix) =>
        [$"{prefix}TILES.BIN", $"{prefix}TOWN.BIN", $"{prefix}MOND.BIN", $"{prefix}SPACE.BIN", $"{prefix}FIGHT.BIN"];

    private static readonly string[] Castles = ["CASTLE.4", "CASTLE.16"];

    private void WriteAll(int extra = 0)
    {
        foreach (var (name, size) in GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(Path.Combine(_directory, name), new byte[size + extra]);
        }
    }

    [Fact]
    public void RequiredFiles_CoverSharedFilesAndEveryAdapter()
    {
        // Act.
        var names = GameFileInspection.RequiredFiles().Select(file => file.Name).ToArray();

        // Assert.
        names.ShouldBe(
            [.. Shared, .. Castles, .. AdapterFiles("CGA"), .. AdapterFiles("EGA"), .. AdapterFiles("T1K")],
            ignoreOrder: true);
    }

    [Theory]
    [InlineData("MAP.BIN", 13104)]
    [InlineData("TCD.BIN", 6840)]
    [InlineData("NIF.BIN", 6720)]
    [InlineData("CASTLE.4", 16192)]
    [InlineData("CASTLE.16", 32000)]
    [InlineData("CGATILES.BIN", 3328)]
    [InlineData("EGATILES.BIN", 6656)]
    [InlineData("T1KTILES.BIN", 6656)]
    [InlineData("CGATOWN.BIN", 816)]
    [InlineData("EGATOWN.BIN", 1632)]
    [InlineData("T1KTOWN.BIN", 1632)]
    [InlineData("CGAMOND.BIN", 1216)]
    [InlineData("EGAMOND.BIN", 2432)]
    [InlineData("T1KMOND.BIN", 2432)]
    [InlineData("CGASPACE.BIN", 7296)]
    [InlineData("EGAFIGHT.BIN", 3192)]
    public void RequiredFiles_UseTheLoaderMinimums(string name, int size) =>
        GameFileInspection.RequiredFiles().ShouldContain((name, size));

    [Fact]
    public void Inspect_AllFilesPresent_IsOk()
    {
        // Arrange.
        WriteAll();

        // Act.
        var report = GameFileInspection.Inspect(_directory);

        // Assert.
        report.IsOk.ShouldBeTrue();
        report.Problems.ShouldBeEmpty();
        report.Files.Count.ShouldBe(GameFileInspection.RequiredFiles().Count);
    }

    [Fact]
    public void Inspect_TrailingExtraBytes_AreAccepted()
    {
        // Arrange.
        WriteAll(extra: 100);

        // Act.
        var report = GameFileInspection.Inspect(_directory);

        // Assert.
        report.IsOk.ShouldBeTrue();
    }

    [Theory]
    [InlineData("CGA")]
    [InlineData("EGA")]
    [InlineData("T1K")]
    public void Inspect_AdapterSetMissingOrShort_IsReported(string prefix)
    {
        // Arrange.
        WriteAll();
        File.Delete(Path.Combine(_directory, $"{prefix}TILES.BIN"));
        File.WriteAllBytes(Path.Combine(_directory, $"{prefix}SPACE.BIN"), new byte[10]);

        // Act.
        var report = GameFileInspection.Inspect(_directory);

        // Assert.
        report.IsOk.ShouldBeFalse();
        report.Problems.Select(p => (p.Name, p.State)).ShouldBe(
            [($"{prefix}TILES.BIN", GameFileState.Missing), ($"{prefix}SPACE.BIN", GameFileState.TooShort)],
            ignoreOrder: true);
    }

    [Fact]
    public void Inspect_OneByteShort_IsTooShort()
    {
        // Arrange.
        WriteAll();
        File.WriteAllBytes(Path.Combine(_directory, "MAP.BIN"), new byte[13103]);

        // Act.
        var report = GameFileInspection.Inspect(_directory);

        // Assert.
        var problem = report.Problems.ShouldHaveSingleItem();
        problem.Name.ShouldBe("MAP.BIN");
        problem.State.ShouldBe(GameFileState.TooShort);
        problem.ActualSize.ShouldBe(13103);
    }

    [Fact]
    public void Inspect_MissingDirectory_ReportsEveryFileMissing()
    {
        // Act.
        var report = GameFileInspection.Inspect(Path.Combine(_directory, "nowhere"));

        // Assert.
        report.Problems.Count.ShouldBe(report.Files.Count);
        report.Problems.ShouldAllBe(p => p.State == GameFileState.Missing);
    }

    [Fact]
    public void ToMessage_ListsProblemsFolderAndNextStep()
    {
        // Arrange.
        WriteAll();
        File.Delete(Path.Combine(_directory, "TCD.BIN"));
        File.WriteAllBytes(Path.Combine(_directory, "NIF.BIN"), new byte[5]);

        // Act.
        string message = GameFileInspection.Inspect(_directory).ToMessage();

        // Assert.
        message.ShouldContain("TCD.BIN: missing");
        message.ShouldContain("NIF.BIN: too short (5 bytes, needs at least 6720)");
        message.ShouldContain($"Game folder: {_directory}");
        message.ShouldContain("--game-dir");
        message.ShouldContain("Copy these files");
    }

    [Fact]
    public void ToMessage_AllOk_SaysSo()
    {
        // Arrange.
        WriteAll();

        // Act.
        string message = GameFileInspection.Inspect(_directory).ToMessage();

        // Assert.
        message.ShouldBe("All game files were found.");
    }
}
