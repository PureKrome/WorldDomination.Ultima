using System.ComponentModel;

namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>
/// Ultima II as the launcher sees it (U2-I, U2-L4): a port program (the player's choice in the launcher's own <c>settings.json</c>, else the game exe beside the launcher) that answers
/// <c>--check</c> and can be started, and the original game folder it is given with <c>--game-dir</c> (the player's choice in the port's own <c>settings.json</c>, then Steam, then GOG,
/// as for Ultima I). With no folder known no argument is passed and the port uses its own default. The game's fix switches are on its own settings screen (F1 in the window) and in the
/// launcher's options window (<see cref="LoadOptionsMenu"/>), which saves to the same file.
/// </summary>
public sealed class UltimaTwoGame(
    string defaultExecutablePath,
    SettingsFile settingsFile,
    LauncherSettingsFile launcherSettingsFile,
    IInstallSources sources,
    ICommandRunner runner,
    IProcessStarter starter,
    TimeSpan? checkTimeout = null)
{
    private const string ExecutableName = "WorldDomination.Ultima.Two.Application";

    /// <summary>The game exe beside the launcher (<c>.exe</c> on Windows).</summary>
    public static string LocateExecutable(string launcherDirectory, bool windows) =>
        Path.Combine(launcherDirectory, windows ? ExecutableName + ".exe" : ExecutableName);

    /// <summary>The game folder the player chose in Settings, or null for automatic.</summary>
    public string? ChosenFolder => settingsFile.Read().GameDirectory;

    /// <summary>The folder the launcher passes to the game, or null when none was chosen or found (the port then uses its own default).</summary>
    public GameFolder? ResolveFolder() => GameFolderResolver.Resolve(ChosenFolder, sources, GameInstall.UltimaTwo);

    /// <summary>The port program path stored in the launcher's settings (as written, even when unusable), or null for the default.</summary>
    public string? ChosenPortProgram => launcherSettingsFile.Read().ExecutablePathOf(GameCatalog.UltimaTwoId);

    /// <summary>The port program to check and start: the player's full path, else the game exe beside the launcher.</summary>
    public PortProgram ResolvePort() => PortProgram.Resolve(launcherSettingsFile.Read().ExecutablePathOf(GameCatalog.UltimaTwoId), defaultExecutablePath);

    /// <summary>Runs the port's <c>--check</c> and maps it to a status.</summary>
    public async Task<GameStatus> CheckAsync(CancellationToken cancellationToken)
    {
        var (folder, port, exeExists) = await Task.Run(
            () =>
            {
                var resolved = ResolvePort();
                return (ResolveFolder(), resolved, File.Exists(resolved.Path));
            },
            cancellationToken).ConfigureAwait(false);
        if (!exeExists)
        {
            return GameStatus.PortNotFound(folder, port);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(checkTimeout ?? UltimaOneGame.DefaultCheckTimeout);
        try
        {
            var result = await runner.RunAsync(port.Path, UltimaOneGame.Arguments(UltimaOneGame.CheckOption, folder), timeout.Token).ConfigureAwait(false);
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

    /// <summary>
    /// Saves the chosen game folder (null clears it so detection applies again) to the port's <c>settings.json</c> and the chosen port program (null clears it so the default beside the
    /// launcher applies) to the launcher's. Both files are read and both paths checked before either is written, so a refusal changes nothing; a write failure after that is reported and
    /// a retry completes it. Other keys are kept, and a file that exists but cannot be read is never overwritten.
    /// </summary>
    public SaveResult Save(string? folder, string? portProgram)
    {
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

        // The port treats a saved folder that is not a full path as a corrupt file and ignores all of it, so such a folder is never written.
        if (!string.IsNullOrWhiteSpace(folder) && !Path.IsPathFullyQualified(folder))
        {
            return new SaveResult.Failed("The game folder must be a full path.");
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
        return port == launcher.ExecutablePathOf(GameCatalog.UltimaTwoId)
            ? gameSaved
            : launcherSettingsFile.Save(launcher.WithExecutablePath(GameCatalog.UltimaTwoId, port));
    }

    /// <summary>True when "Skip this menu" is on for this game (the launcher's own settings).</summary>
    public bool SkipOptionsMenu => launcherSettingsFile.Read().SkipOptionsMenuOf(GameCatalog.UltimaTwoId);

    /// <summary>Saves "Skip this menu" to the launcher's settings; other keys are kept, and an unreadable file is never overwritten.</summary>
    public SaveResult SaveSkipOptionsMenu(bool skip)
    {
        var (launcher, unreadable) = launcherSettingsFile.ReadChecked();
        return unreadable
            ? new SaveResult.Failed("Launcher settings file can't be read. Fix or delete it, then try again.")
            : launcherSettingsFile.Save(launcher.WithSkipOptionsMenu(GameCatalog.UltimaTwoId, skip));
    }

    /// <summary>The options menu for the port's fix switches and extras, read from and written to the port's <c>settings.json</c> (#285).</summary>
    public OptionsMenu LoadOptionsMenu() => OptionsMenu.ForDescriptor(UltimaTwoOptions.Descriptor, settingsFile);

    /// <summary>Starts the port and leaves it running. Returns an error message, or null when it started.</summary>
    public string? Start()
    {
        try
        {
            starter.Start(ResolvePort().Path, UltimaOneGame.Arguments(null, ResolveFolder()));
            return null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return $"The game could not be started: {ex.Message}";
        }
    }
}
