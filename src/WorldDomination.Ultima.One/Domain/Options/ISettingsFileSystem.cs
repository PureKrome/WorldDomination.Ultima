namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The disk operations <see cref="SettingsWriter"/> needs, so a failed write can be tested without a real fault.</summary>
public interface ISettingsFileSystem
{
    /// <summary>The file text, or null when the file does not exist.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be read.</exception>
    string? ReadAllText(string path);

    /// <summary>Creates the folder and any missing parents.</summary>
    void CreateDirectory(string path);

    /// <summary>Writes a new file, replacing one of the same name.</summary>
    void WriteAllText(string path, string text);

    /// <summary>Moves <paramref name="source"/> onto <paramref name="destination"/>, replacing it.</summary>
    void Replace(string source, string destination);

    /// <summary>Deletes a file; a missing file is not an error.</summary>
    void Delete(string path);
}
