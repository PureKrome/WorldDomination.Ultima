namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameCheckTests;

public abstract class GameCheckTestsBase : IDisposable
{
    protected readonly string _root = Directory.CreateTempSubdirectory("game-check-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    protected string Folder(string name) => Path.GetFullPath(Path.Combine(_root, name));

    protected string Populate(string name)
    {
        string directory = Directory.CreateDirectory(Folder(name)).FullName;
        foreach (string exe in ProofOfPurchase.RequiredExecutables)
        {
            File.WriteAllBytes(Path.Combine(directory, exe), [0]);
        }

        foreach (var (file, size) in GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(Path.Combine(directory, file), new byte[size]);
        }

        return directory;
    }

    protected GameCheckResult Run(string? commandLine, string? settingsText = null) =>
        GameCheck.Run(new GameSettingsService(new FakeStore(settingsText), "settings.json"), commandLine, Folder("default"), Folder("saves"), "settings.json");

    internal sealed class FakeStore(string? text) : ISettingsStore
    {
        public string? Read(string path) => text;
    }
}
