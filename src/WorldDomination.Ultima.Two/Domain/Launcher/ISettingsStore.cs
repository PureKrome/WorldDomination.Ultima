namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>Small file seam so settings logic can be tested without the real disk. Read only: the game never writes its settings.</summary>
public interface ISettingsStore
{
    /// <summary>The file text, or null when the file does not exist.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be read.</exception>
    string? Read(string path);
}
