namespace WorldDomination.Ultima.Two.DomainTests.Launcher.ProofOfPurchaseTests;

public sealed class RequiredExecutablesTests
{
    [Fact]
    public void RequiredExecutables_GivenUltimaII_ShouldBeTheSingleProgram()
    {
        // Arrange and act.
        var executables = ProofOfPurchase.RequiredExecutables;

        // Assert.
        executables.ShouldBe(["ULTIMAII.EXE"]);
    }
}
