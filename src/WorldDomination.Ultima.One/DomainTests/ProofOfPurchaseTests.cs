using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class ProofOfPurchaseTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("proof-of-purchase-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void RequiredExecutables_ListsTheFiveGameExecutables()
    {
        // Arrange.
        string[] expected = ["ULTIMA.EXE", "GEN.EXE", "OUT.EXE", "SPACE.EXE", "MONDAIN.EXE"];

        // Act.
        var required = ProofOfPurchase.RequiredExecutables;

        // Assert.
        required.ShouldBe(expected);
    }

    [Fact]
    public void Require_AllExecutablesPresent_DoesNotThrow()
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
    public void Require_ExecutablesMissing_ThrowsNamingEachMissingFile()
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
