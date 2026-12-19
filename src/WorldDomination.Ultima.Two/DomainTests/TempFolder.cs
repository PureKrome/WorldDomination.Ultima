namespace WorldDomination.Ultima.Two.DomainTests;

/// <summary>A scratch folder for a test, removed on dispose.</summary>
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("u2-tests-").FullName;

    public string Combine(string name) => System.IO.Path.Combine(Path, name);

    /// <summary>Writes every required file (and the proof-of-purchase exe) at its minimum size, so the folder passes <c>--check</c>.</summary>
    public void WriteCompleteGame()
    {
        foreach (string exe in Domain.Launcher.ProofOfPurchase.RequiredExecutables)
        {
            File.WriteAllBytes(Combine(exe), [0]);
        }

        foreach (var (name, size) in Domain.Launcher.GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(Combine(name), new byte[size]);
        }
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
