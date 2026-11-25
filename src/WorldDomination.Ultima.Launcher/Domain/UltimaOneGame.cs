using System.ComponentModel;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>
/// Ultima I as the launcher sees it: finds the game folder (U1-10: the player's choice, then Steam, then GOG), asks the game exe for its
/// <c>--check</c> status, starts it, and saves the player's folder choice to the game's <c>settings.json</c> (U1-09).
/// </summary>
public sealed class UltimaOneGame(
    string executablePath,
    SettingsFile settingsFile,
    IInstallSources sources,
    ICommandRunner runner,
    IProcessStarter starter,
    TimeSpan? checkTimeout = null)
{
    public const string GameDirectoryOption = "--game-dir";
    public const string CheckOption = "--check";
    public static readonly TimeSpan DefaultCheckTimeout = TimeSpan.FromSeconds(30);
    private const string ExecutableName = "WorldDomination.Ultima.One.Application";

    /// <summary>The game exe beside the launcher (<c>.exe</c> on Windows).</summary>
    public static string LocateExecutable(string launcherDirectory, bool windows) =>
        Path.Combine(launcherDirectory, windows ? ExecutableName + ".exe" : ExecutableName);

    /// <summary>The game folder the player chose in Settings, or null for automatic.</summary>
    public string? ChosenFolder => settingsFile.Read().GameDirectory;

    /// <summary>The folder the launcher passes to the game, or null when none was chosen or found (the game then uses its own default).</summary>
    public GameFolder? ResolveFolder() => GameFolderResolver.Resolve(ChosenFolder, sources);

    /// <summary>Runs the game's <c>--check</c> and maps it to a status.</summary>
    public async Task<GameStatus> CheckAsync(CancellationToken cancellationToken)
    {
        // Settings, registry and folder probes can block (for example a disconnected network drive), so keep them off the caller's thread.
        var (folder, exeExists) = await Task.Run(() => (ResolveFolder(), File.Exists(executablePath)), cancellationToken).ConfigureAwait(false);
        if (!exeExists)
        {
            return GameStatus.From(
                new CheckResult.Failure("The game program was not found next to the launcher."),
                folder,
                executablePath);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(checkTimeout ?? DefaultCheckTimeout);
        try
        {
            var result = await runner.RunAsync(executablePath, Arguments(CheckOption, folder), timeout.Token).ConfigureAwait(false);
            return GameStatus.From(GameCheckParser.Parse(result), folder, executablePath);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return GameStatus.From(new CheckResult.Failure("The game did not answer in time."), folder, executablePath);
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return GameStatus.From(new CheckResult.Failure($"The game could not be run: {ex.Message}"), folder, executablePath);
        }
    }

    /// <summary>Starts the game with the resolved folder and leaves it running. Returns an error message, or null when it started.</summary>
    public string? Start()
    {
        try
        {
            starter.Start(executablePath, Arguments(null, ResolveFolder()));
            return null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return $"The game could not be started: {ex.Message}";
        }
    }

    /// <summary>Saves the chosen folder (null clears it so detection applies again) to the game's <c>settings.json</c>.</summary>
    public SaveResult SaveChosenFolder(string? folder)
    {
        // Never overwrite a file that exists but cannot be read: the player's comments, typos or other keys would be lost.
        var (current, unreadable) = settingsFile.ReadChecked();
        return unreadable
            ? new SaveResult.Failed("Settings file can't be read. Fix or delete it, then try again.")
            : settingsFile.Save(current with { GameDirectory = string.IsNullOrWhiteSpace(folder) ? null : folder });
    }

    private static List<string> Arguments(string? mode, GameFolder? folder)
    {
        var arguments = new List<string>();
        if (mode is not null)
        {
            arguments.Add(mode);
        }

        if (folder is not null)
        {
            arguments.Add(GameDirectoryOption);
            arguments.Add(folder.Path);
        }

        return arguments;
    }
}
