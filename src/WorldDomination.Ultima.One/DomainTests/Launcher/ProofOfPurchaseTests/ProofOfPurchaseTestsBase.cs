namespace WorldDomination.Ultima.One.DomainTests.Launcher.ProofOfPurchaseTests;

public abstract class ProofOfPurchaseTestsBase : IDisposable
{
    protected readonly string _directory = Directory.CreateTempSubdirectory("proof-of-purchase-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
