namespace WorldDomination.Ultima.One.DomainTests.Launcher.ProofOfPurchaseTests;

public sealed class RequireTests : ProofOfPurchaseTestsBase
{
    [Fact]
    public void Require_GivenAllExecutablesArePresent_ShouldNotThrow()
    {
        // Arrange.
        foreach (string name in ProofOfPurchase.RequiredExecutables)
        {
            File.WriteAllBytes(Path.Combine(_directory, name), []);
        }

        // Act.
        var exception = Record.Exception(() => ProofOfPurchase.Require(_directory));

        // Assert.
        exception.ShouldBeNull();
        ProofOfPurchase.FindMissing(_directory).ShouldBeEmpty();
    }

    [Fact]
    public void Require_GivenMissingExecutables_ShouldThrowNamingEachMissingFile()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_directory, "ULTIMA.EXE"), []);
        File.WriteAllBytes(Path.Combine(_directory, "OUT.EXE"), []);

        // Act.
        var missing = ProofOfPurchase.FindMissing(_directory);
        var exception = Should.Throw<FileNotFoundException>(() => ProofOfPurchase.Require(_directory));

        // Assert.
        missing.ShouldBe(["GEN.EXE", "SPACE.EXE", "MONDAIN.EXE"]);
        exception.Message.ShouldBe("GEN.EXE: file not found.\nSPACE.EXE: file not found.\nMONDAIN.EXE: file not found.");
        exception.FileName.ShouldBe("GEN.EXE");
    }
}
