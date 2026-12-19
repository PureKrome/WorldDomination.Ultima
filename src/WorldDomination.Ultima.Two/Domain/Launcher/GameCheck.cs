namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The check-only mode (<c>--check</c>): runs proof of purchase and the game file inspection against the folder a normal start would use, without
/// throwing, opening a window or writing any file.
/// </summary>
public static class GameCheck
{
    public const int SchemaVersion = 1;
    public const string GameName = "ultima2";

    /// <summary>The default folder is only worked out when neither <c>--game-dir</c> nor the settings file names one.</summary>
    public static GameCheckResult Run(
        GameSettingsService settings,
        string? commandLineDirectory,
        Func<string> defaultDirectory,
        string saveDirectory,
        string? settingsPath,
        IGameFileResolver? resolver = null)
    {
        var resolved = settings.ResolveGameDirectory(commandLineDirectory, defaultDirectory);
        try
        {
            var missing = ProofOfPurchase.FindMissing(resolved.Directory, resolver);
            var files = GameFileInspection.Inspect(resolved.Directory, resolver).Problems
                .Select(file => new GameCheckFile(file.Name, file.State, file.ActualSize, file.MinimumSize))
                .ToArray();
            return new GameCheckResult(
                SchemaVersion, GameName, missing.Count == 0 && files.Length == 0, resolved.Directory, resolved.Source,
                saveDirectory, settingsPath, missing, files);
        }
        catch (AmbiguousGameFileException ex)
        {
            // --check always prints a result; the ambiguity is reported instead of escaping.
            return new GameCheckResult(
                SchemaVersion, GameName, false, resolved.Directory, resolved.Source, saveDirectory, settingsPath, [], [], ex.Message);
        }
    }
}
