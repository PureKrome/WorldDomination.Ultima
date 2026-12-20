using System.ComponentModel;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>
/// Ultima II as the launcher sees it (U2-I): a port program (the player's choice in the launcher's own <c>settings.json</c>, else the game exe beside the launcher) that answers
/// <c>--check</c> and can be started. The launcher passes no game folder: the port reads its own <c>settings.json</c> and the Steam default, as <c>--check</c> reports. The game's
/// fix switches are on its own settings screen (F1 in the window), so the launcher has no options menu for it.
/// </summary>
public sealed class UltimaTwoGame(
    string defaultExecutablePath,
    LauncherSettingsFile launcherSettingsFile,
    ICommandRunner runner,
    IProcessStarter starter,
    TimeSpan? checkTimeout = null)
{
    private const string CheckOption = "--check";
    private const string ExecutableName = "WorldDomination.Ultima.Two.Application";

    /// <summary>The game exe beside the launcher (<c>.exe</c> on Windows).</summary>
    public static string LocateExecutable(string launcherDirectory, bool windows) =>
        Path.Combine(launcherDirectory, windows ? ExecutableName + ".exe" : ExecutableName);

    /// <summary>The port program to check and start: the player's full path, else the game exe beside the launcher.</summary>
    public PortProgram ResolvePort() => PortProgram.Resolve(launcherSettingsFile.Read().ExecutablePathOf(GameCatalog.UltimaTwoId), defaultExecutablePath);

    /// <summary>Runs the port's <c>--check</c> and maps it to a status.</summary>
    public async Task<GameStatus> CheckAsync(CancellationToken cancellationToken)
    {
        var (port, exeExists) = await Task.Run(
            () =>
            {
                var resolved = ResolvePort();
                return (resolved, File.Exists(resolved.Path));
            },
            cancellationToken).ConfigureAwait(false);
        if (!exeExists)
        {
            return GameStatus.PortNotFound(null, port);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(checkTimeout ?? UltimaOneGame.DefaultCheckTimeout);
        try
        {
            var result = await runner.RunAsync(port.Path, [CheckOption], timeout.Token).ConfigureAwait(false);
            return GameStatus.From(GameCheckParser.Parse(result), null, port);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return GameStatus.From(new CheckResult.Failure("The game did not answer in time."), null, port);
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return GameStatus.From(new CheckResult.Failure($"The game could not be run: {ex.Message}"), null, port);
        }
    }

    /// <summary>Starts the port and leaves it running. Returns an error message, or null when it started.</summary>
    public string? Start()
    {
        try
        {
            starter.Start(ResolvePort().Path, []);
            return null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception)
        {
            return $"The game could not be started: {ex.Message}";
        }
    }
}
