namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// Reads the game's <c>settings.json</c>. A missing, unreadable or corrupt file gives the defaults and is never changed, deleted or created.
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
            if (parsed is null || !IsUsableDirectory(parsed.GameDirectory) || !IsUsableVideo(parsed.Video))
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

    /// <summary>The video adapter to use: the saved one, else the default.</summary>
    public DisplayAdapter Video => DisplayAdapters.TryParse(_settings.Video, out var adapter) ? adapter : DisplayAdapters.Default;

    /// <summary>Precedence: <c>--game-dir</c> (this run only), then the settings file, then <paramref name="defaultDirectory"/>.</summary>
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

    private static bool IsUsableVideo(string? video) => string.IsNullOrWhiteSpace(video) || DisplayAdapters.TryParse(video, out _);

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
