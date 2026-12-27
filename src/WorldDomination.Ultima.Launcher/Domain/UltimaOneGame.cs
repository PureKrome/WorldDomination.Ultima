using System.ComponentModel;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>
/// Ultima I as the launcher sees it. Two locations: the original game install (U1-10: the player's choice in the game's <c>settings.json</c>,
/// then Steam, then GOG) and the port program (the player's choice in the launcher's own <c>settings.json</c>, else the game exe beside the
/// launcher). Asks the port for its <c>--check</c> status, starts it, and saves both choices (U1-09).
/// </summary>
public sealed class UltimaOneGame(
    string defaultExecutablePath,
    SettingsFile settingsFile,
    LauncherSettingsFile launcherSettingsFile,
    IInstallSources sources,
    ICommandRunner runner,
    IProcessStarter starter,
    TimeSpan? checkTimeout = null,
    string? embeddedDescriptor = null)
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

    /// <summary>The port program path stored in the launcher's settings (as written, even when unusable), or null for the default.</summary>
    public string? ChosenPortProgram => launcherSettingsFile.Read().ExecutablePathOf(GameCatalog.UltimaOneId);

    /// <summary>The folder the launcher passes to the game, or null when none was chosen or found (the game then uses its own default).</summary>
    public GameFolder? ResolveFolder() => GameFolderResolver.Resolve(ChosenFolder, sources);

    /// <summary>The port program to check and start: the player's full path, else the game exe beside the launcher.</summary>
    public PortProgram ResolvePort() => PortProgram.Resolve(ChosenPortProgram, defaultExecutablePath);

    /// <summary>Runs the port's <c>--check</c> and maps it to a status.</summary>
    public async Task<GameStatus> CheckAsync(CancellationToken cancellationToken)
    {
        // Settings, registry and folder probes can block (for example a disconnected network drive), so keep them off the caller's thread.
        var (folder, port, exeExists) = await Task.Run(
            () =>
            {
                var resolvedPort = ResolvePort();
                return (ResolveFolder(), resolvedPort, File.Exists(resolvedPort.Path));
            },
            cancellationToken).ConfigureAwait(false);
        if (!exeExists)
        {
            return GameStatus.PortNotFound(folder, port);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(checkTimeout ?? DefaultCheckTimeout);
        try
        {
            var result = await runner.RunAsync(port.Path, Arguments(CheckOption, folder), timeout.Token).ConfigureAwait(false);
            return GameStatus.From(GameCheckParser.Parse(result), folder, port);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return GameStatus.From(new CheckResult.Failure("The game did not answer in time."), folder, port);
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return GameStatus.From(new CheckResult.Failure($"The game could not be run: {ex.Message}"), folder, port);
        }
    }

    /// <summary>Starts the port with the resolved folder and leaves it running. Returns an error message, or null when it started.</summary>
    public string? Start()
    {
        try
        {
            starter.Start(ResolvePort().Path, Arguments(null, ResolveFolder()));
            return null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return $"The game could not be started: {ex.Message}";
        }
    }

    /// <summary>True when "Skip this menu" is on for this game (the launcher's own settings).</summary>
    public bool SkipOptionsMenu => launcherSettingsFile.Read().SkipOptionsMenuOf(GameCatalog.UltimaOneId);

    /// <summary>Saves "Skip this menu" to the launcher's settings; other keys are kept, and an unreadable file is never overwritten.</summary>
    public SaveResult SaveSkipOptionsMenu(bool skip)
    {
        var (launcher, unreadable) = launcherSettingsFile.ReadChecked();
        return unreadable
            ? new SaveResult.Failed("Launcher settings file can't be read. Fix or delete it, then try again.")
            : launcherSettingsFile.Save(launcher.WithSkipOptionsMenu(GameCatalog.UltimaOneId, skip));
    }

    /// <summary>Loads the options menu from the descriptor beside the port program (else the launcher's embedded copy) and the game's <c>settings.json</c>.</summary>
    public OptionsMenu LoadOptionsMenu() => OptionsMenu.Load(OptionsMenu.DescriptorPathFor(ResolvePort().Path), settingsFile, embeddedDescriptor);

    /// <summary>
    /// Saves the chosen game folder (null clears it so detection applies again) to the game's <c>settings.json</c> and the chosen port program
    /// (null clears it so the default beside the launcher applies) to the launcher's. Both files are read and the port path checked before
    /// either is written, so a refusal changes nothing; a write failure after that is reported and a retry completes it.
    /// </summary>
    public SaveResult Save(string? folder, string? portProgram)
    {
        // Never overwrite a file that exists but cannot be read: the player's comments, typos or other keys would be lost.
        var (_, gameUnreadable) = settingsFile.ReadChecked();
        if (gameUnreadable)
        {
            return new SaveResult.Failed("Settings file can't be read. Fix or delete it, then try again.");
        }

        var (launcher, launcherUnreadable) = launcherSettingsFile.ReadChecked();
        if (launcherUnreadable)
        {
            return new SaveResult.Failed("Launcher settings file can't be read. Fix or delete it, then try again.");
        }

        string? port = string.IsNullOrWhiteSpace(portProgram) ? null : portProgram;
        if (port is not null && !Path.IsPathFullyQualified(port))
        {
            return new SaveResult.Failed("The port program must be a full path.");
        }

        var gameSaved = settingsFile.SaveGameDirectory(folder);
        if (gameSaved is SaveResult.Failed)
        {
            return gameSaved;
        }

        // Nothing to write (and no file to create) when the port choice did not change.
        return port == launcher.ExecutablePathOf(GameCatalog.UltimaOneId)
            ? gameSaved
            : launcherSettingsFile.Save(launcher.WithExecutablePath(GameCatalog.UltimaOneId, port));
    }

    internal static List<string> Arguments(string? mode, GameFolder? folder)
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
