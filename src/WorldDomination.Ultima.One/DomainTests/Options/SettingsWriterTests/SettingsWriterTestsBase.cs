using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests;

namespace WorldDomination.Ultima.One.DomainTests.Options.SettingsWriterTests;

public abstract class SettingsWriterTestsBase : IDisposable
{
    protected readonly string _root = Directory.CreateTempSubdirectory("settings-writer-").FullName;

    internal static readonly OptionsDescriptor Descriptor = OptionsDescriptorFixture.Sample();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    protected string SettingsPath => Path.Combine(_root, "data", "settings.json");

    internal static Dictionary<string, OptionValue?> Changes(string id, OptionValue? value) => new() { [id] = value };

    protected string[] Files() => Directory.GetFiles(Path.GetDirectoryName(SettingsPath)!).Select(Path.GetFileName).OfType<string>().Order().ToArray();

    /// <summary>A disk that fails the chosen operation, to prove a failed write leaves the old file.</summary>
    internal sealed class FailingFileSystem(string failing) : ISettingsFileSystem
    {
        private readonly DiskSettingsFileSystem _disk = new();

        public string? ReadAllText(string path) =>
            failing == nameof(ReadAllText) ? throw new IOException("read failed") : _disk.ReadAllText(path);

        public void CreateDirectory(string path) => _disk.CreateDirectory(path);

        public void WriteAllText(string path, string text)
        {
            _disk.WriteAllText(path, text);
            if (failing == nameof(WriteAllText))
            {
                throw new IOException("write failed");
            }
        }

        public void Replace(string source, string destination)
        {
            if (failing == nameof(Replace))
            {
                throw new UnauthorizedAccessException("replace failed");
            }

            _disk.Replace(source, destination);
        }

        public void Delete(string path) => _disk.Delete(path);
    }

    internal sealed class DoubleFailingFileSystem : ISettingsFileSystem
    {
        public string? ReadAllText(string path) => null;

        public void CreateDirectory(string path)
        {
        }

        public void WriteAllText(string path, string text)
        {
        }

        public void Replace(string source, string destination) => throw new IOException("replace failed");

        public void Delete(string path) => throw new UnauthorizedAccessException("delete failed");
    }
}
