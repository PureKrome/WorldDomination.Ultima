namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>Where the game's own <c>settings.json</c> lives: <c>&lt;root&gt;/world-domination.ultima/ultima2/settings.json</c>, in the game's own folder under the shared root.</summary>
public static class SettingsLocation
{
    public const string ApplicationFolder = "world-domination.ultima";
    public const string GameFolder = "ultima2";
    public const string FileName = "settings.json";
    public const string AudioLogFileName = "audio.log";

    /// <summary>
    /// The full path of the game's <c>settings.json</c>, or null when the OS gives no usable per-user folder (settings are then not persisted).
    /// Windows: <c>Documents\Games</c>. Linux: <c>$XDG_CONFIG_HOME</c> when it is an absolute path, else <c>~/.config</c>.
    /// macOS: <c>~/Library/Application Support</c>.
    /// </summary>
    public static string? Resolve(SettingsEnvironment environment)
    {
        string? root = ResolveRoot(environment);
        return root is null ? null : Path.Combine(root, ApplicationFolder, GameFolder, FileName);
    }

    /// <summary>The full path of <c>audio.log</c>, beside <c>settings.json</c> (never in the game folder), or null when there is no settings folder.</summary>
    public static string? ResolveAudioLog(SettingsEnvironment environment)
    {
        string? root = ResolveRoot(environment);
        return root is null ? null : Path.Combine(root, ApplicationFolder, GameFolder, AudioLogFileName);
    }

    /// <summary>The per-user data root the settings live under, or null when the OS gives no usable per-user folder.</summary>
    public static string? ResolveRoot(SettingsEnvironment environment) => environment.Platform switch
    {
        SettingsPlatform.Windows => Under(environment.Documents, "Games"),
        SettingsPlatform.MacOs => Under(environment.Home, "Library", "Application Support"),
        _ => IsUsable(environment.XdgConfigHome) ? environment.XdgConfigHome : Under(environment.Home, ".config")
    };

    private static bool IsUsable(string? path) => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);

    private static string? Under(string? baseFolder, params string[] parts) =>
        IsUsable(baseFolder) ? Path.Combine([baseFolder!, .. parts]) : null;
}
