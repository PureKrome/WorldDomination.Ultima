namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>Raised when two or more files in the game folder differ from the wanted name only by letter case.</summary>
public sealed class AmbiguousGameFileException(string name, IReadOnlyList<string> candidates)
    : IOException($"{name}: ambiguous file name; the game folder holds {string.Join(", ", candidates)}. Remove the duplicates.")
{
    public IReadOnlyList<string> Candidates { get; } = candidates;
}
