namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public abstract class GameSettingsBugsTestsBase : IDisposable
{
    protected readonly string _folder = Path.Combine(Path.GetTempPath(), "u2-settings-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    internal sealed class Store(string? text) : ISettingsStore, ISettingsWriter
    {
        public string? Written { get; private set; }

        public Exception? Failure { get; init; }

        public string? Read(string path) => text;

        public void Write(string path, string content)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Written = content;
        }
    }
}
