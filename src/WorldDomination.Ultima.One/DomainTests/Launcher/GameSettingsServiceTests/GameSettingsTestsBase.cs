namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

public abstract class GameSettingsTestsBase : IDisposable
{
    protected readonly string _root = Directory.CreateTempSubdirectory("game-settings-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    protected string SettingsPath => Path.Combine(_root, "data", "settings.json");

    protected string Folder(string name) => Path.GetFullPath(Path.Combine(_root, name));

    internal static string Json(string directory) => $$"""{"gameDirectory": {{System.Text.Json.JsonSerializer.Serialize(directory)}}}""";

    internal sealed class FakeStore : ISettingsStore
    {
        public string? Text { get; init; }
        public Exception? ReadError { get; init; }

        public string? Read(string path) => ReadError is null ? Text : throw ReadError;
    }
}
