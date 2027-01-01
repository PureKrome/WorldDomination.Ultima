using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameCheckTests.GameCheckFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameCheckTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenACompleteFolder_ShouldBeReadyWithExitCodeZero()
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
    public void Run_GivenAnEmptyFolder_ShouldReportExecutableAndEveryFileWithExitCodeOne()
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
    public void Run_GivenNoFolder_ShouldUseTheDefaultFolder()
    {
        // Arrange and act.
        var result = Run(null, new GameFileResolver(_ => []));

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Default);
        result.GameDirectory.ShouldBe(Path.GetFullPath("u2-default"));
    }

    [Fact]
    public void Run_GivenAmbiguousNames_ShouldReportTheProblemInsteadOfThrowing()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["ULTIMAII.EXE", "ultimaii.exe"]);

        // Act.
        var result = Run("anywhere", resolver);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.Error.ShouldNotBeNull().ShouldContain("ambiguous");
    }
}
