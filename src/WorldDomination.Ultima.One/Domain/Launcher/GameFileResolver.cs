namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>Raised when two or more files in the game folder differ from the wanted name only by letter case.</summary>
public sealed class AmbiguousGameFileException(string name, IReadOnlyList<string> candidates)
    : IOException($"{name}: ambiguous file name; the game folder holds {string.Join(", ", candidates)}. Remove the duplicates.")
{
    public IReadOnlyList<string> Candidates { get; } = candidates;
}

/// <summary>Finds a game file by name ignoring letter case, so assets resolve on case-sensitive file systems (Linux).</summary>
public interface IGameFileResolver
{
    /// <summary>The full path of the file, or null when the folder or file does not exist.</summary>
    /// <exception cref="AmbiguousGameFileException">Several files match only by letter case.</exception>
    string? Find(string directory, string name);
}

/// <summary>
/// The one case-insensitive lookup the launcher, startup checks and asset readers share. The file names of a folder come from
/// <paramref name="listFileNames"/> (the real directory by default), so tests need no real file system.
/// </summary>
public sealed class GameFileResolver(Func<string, IEnumerable<string>>? listFileNames = null) : IGameFileResolver
{
    /// <summary>The resolver over the real file system.</summary>
    public static GameFileResolver Default { get; } = new();

    private readonly Func<string, IEnumerable<string>> _listFileNames = listFileNames ?? ListDirectory;

    public string? Find(string directory, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var matches = _listFileNames(directory)
            .Select(Path.GetFileName)
            .Where(file => string.Equals(file, name, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToArray();
        return matches.Length switch
        {
            0 => null,
            1 => Path.Combine(directory, matches[0]!),
            _ => throw new AmbiguousGameFileException(name, matches!)
        };
    }

    private static IEnumerable<string> ListDirectory(string directory) =>
        Directory.Exists(directory) ? Directory.EnumerateFiles(directory) : [];
}
