namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The real disk: reads the file, and replaces it through a temporary file in the same folder so a failed write keeps the old one.</summary>
public sealed class FileSettingsStore : ISettingsStore, ISettingsWriter
{
    public string? Read(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

    public void Write(string path, string text)
    {
        string? folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string staged = path + ".tmp";
        File.WriteAllText(staged, text);
        File.Move(staged, path, overwrite: true);
    }
}
