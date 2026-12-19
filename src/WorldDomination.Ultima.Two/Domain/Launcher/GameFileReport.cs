namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The result of inspecting the Ultima II game data files. Reusable by any host.</summary>
public sealed class GameFileReport(string gameDirectory, IReadOnlyList<GameFileCheck> files)
{
    public string GameDirectory { get; } = gameDirectory;
    public IReadOnlyList<GameFileCheck> Files { get; } = files;
    public IReadOnlyList<GameFileCheck> Problems { get; } = files.Where(file => file.State != GameFileState.Ok).ToArray();
    public bool IsOk => Problems.Count == 0;

    /// <summary>Host-only text; DOS has no counterpart.</summary>
    public string ToMessage()
    {
        if (IsOk)
        {
            return "All game files were found.";
        }

        var lines = Problems.Select(file => file.State == GameFileState.Missing
            ? $"{file.Name}: missing"
            : $"{file.Name}: too short ({file.ActualSize} bytes, needs at least {file.MinimumSize})");
        return "Some game files are missing or too short.\n\n"
            + string.Join('\n', lines)
            + $"\n\nGame folder: {GameDirectory}\n\n"
            + "Copy these files from your Ultima II install into that folder, or start the game with --game-dir <path> pointing at your Ultima II install.";
    }
}
