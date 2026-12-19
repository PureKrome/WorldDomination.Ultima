namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// Startup proof of purchase: the original game executable must exist in the game directory (any letter case).
/// Only its presence is checked; it is never opened or read.
/// </summary>
public static class ProofOfPurchase
{
    private static readonly string[] Executables = ["ULTIMAII.EXE"];

    public static IReadOnlyList<string> RequiredExecutables => Executables;

    /// <exception cref="AmbiguousGameFileException">Two files differ from an executable name only by letter case.</exception>
    public static IReadOnlyList<string> FindMissing(string gameDirectory, IGameFileResolver? resolver = null)
    {
        resolver ??= GameFileResolver.Default;
        return Executables.Where(name => resolver.Find(gameDirectory, name) is null).ToArray();
    }
}
