namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The real disk.</summary>
public sealed class DiskSettingsFileSystem : ISettingsFileSystem
{
    /// <inheritdoc />
    public string? ReadAllText(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

    /// <inheritdoc />
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    /// <inheritdoc />
    public void WriteAllText(string path, string text) => File.WriteAllText(path, text);

    /// <inheritdoc />
    public void Replace(string source, string destination) => File.Move(source, destination, overwrite: true);

    /// <inheritdoc />
    public void Delete(string path) => File.Delete(path);
}
