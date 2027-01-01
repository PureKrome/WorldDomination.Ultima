namespace WorldDomination.Ultima.Two.DomainTests.Launcher.ProofOfPurchaseTests;

public sealed class FindMissingTests
{
    [Theory]
    [InlineData("ULTIMAII.EXE", 0)]
    [InlineData("ultimaii.exe", 0)]
    [InlineData("OTHER.EXE", 1)]
    public void FindMissing_GivenAFolder_ShouldReportOnlyAbsentExecutables(string present, int expectedMissing)
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => [present]);

        // Act.
        var missing = ProofOfPurchase.FindMissing("d", resolver);

        // Assert.
        missing.Count.ShouldBe(expectedMissing);
    }
}
