using static WorldDomination.Ultima.One.DomainTests.Launcher.GameFileInspectionTests.GameFileInspectionTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileInspectionTests;

public sealed class RequiredFilesTests
{
    [Fact]
    public void RequiredFiles_GivenSharedFilesAndEveryAdapter_ShouldCoverThemAll()
    {
        // Act.
        var names = GameFileInspection.RequiredFiles().Select(file => file.Name).ToArray();

        // Assert.
        names.ShouldBe(
            [.. GameFileInspectionTestsBase.Shared, .. Castles, .. AdapterFiles("CGA"), .. AdapterFiles("EGA"), .. AdapterFiles("T1K")],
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
    public void RequiredFiles_GivenEachRequiredFile_ShouldUseTheLoaderMinimum(string name, int size) =>
        GameFileInspection.RequiredFiles().ShouldContain((name, size));
}
