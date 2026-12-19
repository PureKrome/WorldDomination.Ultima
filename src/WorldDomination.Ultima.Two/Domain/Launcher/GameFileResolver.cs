namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The one case-insensitive lookup the startup checks and asset readers share. The file names of a folder come from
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
