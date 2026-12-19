using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class ProofOfPurchaseTests
{
    [Fact]
    public void RequiredExecutables_UltimaII_IsTheSingleProgram()
    {
        // Arrange and act.
        var executables = ProofOfPurchase.RequiredExecutables;

        // Assert.
        executables.ShouldBe(["ULTIMAII.EXE"]);
    }

    [Theory]
    [InlineData("ULTIMAII.EXE", 0)]
    [InlineData("ultimaii.exe", 0)]
    [InlineData("OTHER.EXE", 1)]
    public void FindMissing_Folder_ReportsOnlyAbsentExecutables(string present, int expectedMissing)
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => [present]);

        // Act.
        var missing = ProofOfPurchase.FindMissing("d", resolver);

        // Assert.
        missing.Count.ShouldBe(expectedMissing);
    }
}
