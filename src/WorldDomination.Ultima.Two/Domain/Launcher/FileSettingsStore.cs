namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The real disk, read only.</summary>
public sealed class FileSettingsStore : ISettingsStore
{
    public string? Read(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
}
