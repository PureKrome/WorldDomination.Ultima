namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>Finds a game file by name ignoring letter case, so assets resolve on case-sensitive file systems (Linux).</summary>
public interface IGameFileResolver
{
    /// <summary>The full path of the file, or null when the folder or file does not exist.</summary>
    /// <exception cref="AmbiguousGameFileException">Several files match only by letter case.</exception>
    string? Find(string directory, string name);
}
