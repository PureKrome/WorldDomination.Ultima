using WorldDomination.Ultima.One.DomainTests.Launcher.GameFileInspectionTests;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileReportTests;

public sealed class ToMessageTests : GameFileInspectionTestsBase
{
    [Fact]
    public void ToMessage_GivenProblems_ShouldListTheProblemsFolderAndNextStep()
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
    public void ToMessage_GivenAllFilesOk_ShouldSaySo()
    {
        // Arrange.
        WriteAll();

        // Act.
        string message = GameFileInspection.Inspect(_directory).ToMessage();

        // Assert.
        message.ShouldBe("All game files were found.");
    }
}
