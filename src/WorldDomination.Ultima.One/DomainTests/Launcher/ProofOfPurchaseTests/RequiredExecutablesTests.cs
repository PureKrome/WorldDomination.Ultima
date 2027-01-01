namespace WorldDomination.Ultima.One.DomainTests.Launcher.ProofOfPurchaseTests;

public sealed class RequiredExecutablesTests
{
    [Fact]
    public void RequiredExecutables_GivenTheLauncher_ShouldListTheFiveGameExecutables()
    {
        // Arrange.
        string[] expected = ["ULTIMA.EXE", "GEN.EXE", "OUT.EXE", "SPACE.EXE", "MONDAIN.EXE"];

        // Act.
        var required = ProofOfPurchase.RequiredExecutables;

        // Assert.
        required.ShouldBe(expected);
    }
}
