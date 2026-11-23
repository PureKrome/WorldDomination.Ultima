namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// Startup proof of purchase: the original game executables must exist in the game directory.
/// Only their presence is checked; they are never opened or read.
/// </summary>
public static class ProofOfPurchase
{
    private static readonly string[] Executables = ["ULTIMA.EXE", "GEN.EXE", "OUT.EXE", "SPACE.EXE", "MONDAIN.EXE"];

    public static IReadOnlyList<string> RequiredExecutables => Executables;

    public static IReadOnlyList<string> FindMissing(string gameDirectory) =>
        Executables.Where(name => !File.Exists(Path.Combine(gameDirectory, name))).ToArray();

    /// <exception cref="FileNotFoundException">One or more executables are missing.</exception>
    public static void Require(string gameDirectory)
    {
        var missing = FindMissing(gameDirectory);
        if (missing.Count > 0)
        {
            throw new FileNotFoundException(
                string.Join('\n', missing.Select(name => $"{name}: file not found.")),
                missing[0]);
        }
    }
}
