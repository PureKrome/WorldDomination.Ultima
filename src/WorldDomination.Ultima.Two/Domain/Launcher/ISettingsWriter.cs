namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The one write the game makes to its <c>settings.json</c>: the settings screen's fix switches. Separate from <see cref="ISettingsStore"/> so reading stays read only.</summary>
public interface ISettingsWriter
{
    /// <summary>Replaces the file with <paramref name="text"/>, creating the folder when needed. A failed write leaves the old file in place.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be written.</exception>
    void Write(string path, string text);
}
