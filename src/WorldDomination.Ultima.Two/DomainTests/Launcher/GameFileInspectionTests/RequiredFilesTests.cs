namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameFileInspectionTests;

public sealed class RequiredFilesTests
{
    [Fact]
    public void RequiredFiles_GivenCga_ShouldListPicturesPlayerAndMonstersWithReadSizes()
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
    public void RequiredFiles_GivenAnUnknownAdapter_ShouldThrow()
    {
        // Arrange and act.
        var exception = Record.Exception(() => GameFileInspection.RequiredFiles((DisplayAdapter)99));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RequiredFiles_GivenAllAdapters_ShouldMatchCga()
    {
        // Arrange and act.
        var all = GameFileInspection.RequiredFiles();

        // Assert.
        all.ShouldBe(GameFileInspection.RequiredFiles(DisplayAdapter.Cga), ignoreOrder: true);
    }
}
