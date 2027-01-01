using System.Text;

namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SidecarPlayerFileTests;

public abstract class SidecarPlayerFileTestsBase : IDisposable
{
    protected readonly string _save = Path.Combine(Path.GetTempPath(), "u2-sidecar-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_save))
        {
            Directory.Delete(_save, recursive: true);
        }
    }

    protected string SidecarPath => Path.Combine(_save, "PLAYER.json");

    internal static PlayerRecord Character(string name)
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        PlayerRecord.TryRead(file, out var record);
        return record!;
    }

    protected SidecarPlayerFile Open() => new(new SaveFolderPlayerFile(_save), _save);
}
