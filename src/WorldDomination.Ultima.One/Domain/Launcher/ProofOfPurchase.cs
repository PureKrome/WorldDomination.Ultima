namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// Startup proof of purchase: the original game executables must exist in the game directory (any letter case).
/// Only their presence is checked; they are never opened or read.
/// </summary>
public static class ProofOfPurchase
{
    private static readonly string[] Executables = ["ULTIMA.EXE", "GEN.EXE", "OUT.EXE", "SPACE.EXE", "MONDAIN.EXE"];

    public static IReadOnlyList<string> RequiredExecutables => Executables;

    /// <exception cref="AmbiguousGameFileException">Two files differ from an executable name only by letter case.</exception>
    public static IReadOnlyList<string> FindMissing(string gameDirectory, IGameFileResolver? resolver = null)
    {
        resolver ??= GameFileResolver.Default;
        return Executables.Where(name => resolver.Find(gameDirectory, name) is null).ToArray();
    }

    /// <exception cref="FileNotFoundException">One or more executables are missing.</exception>
    /// <exception cref="AmbiguousGameFileException">Two files differ from an executable name only by letter case.</exception>
    public static void Require(string gameDirectory, IGameFileResolver? resolver = null)
    {
        var missing = FindMissing(gameDirectory, resolver);
        if (missing.Count > 0)
        {
            throw new FileNotFoundException(
                string.Join('\n', missing.Select(name => $"{name}: file not found.")),
                missing[0]);
        }
    }
}
