namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileInspectionTests;

public sealed class InspectTests : GameFileInspectionTestsBase
{
    [Fact]
    public void Inspect_GivenAllFilesPresent_ShouldBeOk()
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
    public void Inspect_GivenTrailingExtraBytes_ShouldAcceptThem()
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
    public void Inspect_GivenAnAdapterSetThatIsMissingOrShort_ShouldReportIt(string prefix)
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
    public void Inspect_GivenAFileOneByteShort_ShouldReportItAsTooShort()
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
    public void Inspect_GivenAMissingDirectory_ShouldReportEveryFileMissing()
    {
        // Act.
        var report = GameFileInspection.Inspect(Path.Combine(_directory, "nowhere"));

        // Assert.
        report.Problems.Count.ShouldBe(report.Files.Count);
        report.Problems.ShouldAllBe(p => p.State == GameFileState.Missing);
    }
}
