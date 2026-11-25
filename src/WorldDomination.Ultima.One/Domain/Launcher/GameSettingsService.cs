namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>Small file seam so settings logic can be tested without the real disk. Read only: the game never writes its settings.</summary>
public interface ISettingsStore
{
    /// <summary>The file text, or null when the file does not exist.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be read.</exception>
    string? Read(string path);
}

/// <summary>Where the game folder used for a run came from.</summary>
public enum GameDirectorySource
{
    CommandLine,
    Settings,
    Default
}

/// <summary>The game folder for this run and where it came from.</summary>
public sealed record ResolvedGameDirectory(string Directory, GameDirectorySource Source);

/// <summary>
/// Reads the game's <c>settings.json</c> (U1-09). This class only reads it; the player edits it by hand, the launcher writes it, and the game itself may write it only through <c>SettingsWriter</c> (U1-11 auto-save, revised from the #20 read-only rule). A missing,
/// unreadable or corrupt file gives the defaults and is never changed, deleted or created.
/// </summary>
public sealed class GameSettingsService
{
    private readonly GameSettings _settings = new();

    public GameSettingsService(ISettingsStore store, string? path)
    {
        if (path is null)
        {
            return;
        }

        try
        {
            string? text = store.Read(path);
            if (text is null)
            {
                return;
            }

            var parsed = GameSettings.TryParse(text);
            if (parsed is null || !IsUsableDirectory(parsed.GameDirectory))
            {
                LoadFailed = true;
                return;
            }

            _settings = parsed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LoadFailed = true;
        }
    }

    /// <summary>The settings read from the file, or the defaults.</summary>
    public GameSettings Settings => _settings;

    /// <summary>True when an existing file could not be read or parsed and the defaults were used.</summary>
    public bool LoadFailed { get; }

    /// <summary>Precedence: <c>--game-dir</c> (this run only), then the settings file, then <paramref name="defaultDirectory"/>.</summary>
    public ResolvedGameDirectory ResolveGameDirectory(string? commandLineDirectory, string defaultDirectory) =>
        ResolveGameDirectory(commandLineDirectory, () => defaultDirectory);

    /// <summary>As above, but <paramref name="defaultDirectory"/> is only called when the default is actually used.</summary>
    public ResolvedGameDirectory ResolveGameDirectory(string? commandLineDirectory, Func<string> defaultDirectory)
    {
        if (!string.IsNullOrWhiteSpace(commandLineDirectory))
        {
            return new(Path.GetFullPath(commandLineDirectory), GameDirectorySource.CommandLine);
        }

        return string.IsNullOrWhiteSpace(_settings.GameDirectory)
            ? new(Path.GetFullPath(defaultDirectory()), GameDirectorySource.Default)
            : new(Path.GetFullPath(_settings.GameDirectory), GameDirectorySource.Settings);
    }

    // A saved folder must be blank (use the default) or a full path the OS accepts; anything else counts as corrupt.
    private static bool IsUsableDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return true;
        }

        try
        {
            return Path.IsPathFullyQualified(directory) && Path.GetFullPath(directory).Length > 0;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return false;
        }
    }
}

/// <summary>The real disk, read only.</summary>
public sealed class FileSettingsStore : ISettingsStore
{
    public string? Read(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
}
