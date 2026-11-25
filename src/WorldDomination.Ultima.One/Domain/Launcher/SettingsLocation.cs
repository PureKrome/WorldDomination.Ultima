namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>The operating-system families whose per-user data root differs (U1-09).</summary>
public enum SettingsPlatform
{
    Windows,
    Linux,
    MacOs
}

/// <summary>
/// The facts about the machine that decide where settings live. Injectable so every OS can be tested on any host.
/// A value that is null or empty is treated as not provided.
/// </summary>
/// <param name="Platform">The OS family.</param>
/// <param name="Documents">The user's Documents folder (Windows).</param>
/// <param name="Home">The user's home folder (Linux, macOS).</param>
/// <param name="XdgConfigHome">The value of <c>$XDG_CONFIG_HOME</c> (Linux).</param>
public sealed record SettingsEnvironment(SettingsPlatform Platform, string? Documents, string? Home, string? XdgConfigHome)
{
    /// <summary>The environment of the running process.</summary>
    public static SettingsEnvironment Current() => new(
        OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux,
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"));
}

/// <summary>Where the game's own <c>settings.json</c> lives (U1-09): <c>&lt;root&gt;/world-domination.ultima/ultima1/settings.json</c>.</summary>
public static class SettingsLocation
{
    public const string ApplicationFolder = "world-domination.ultima";
    public const string GameFolder = "ultima1";
    public const string FileName = "settings.json";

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

    /// <summary>
    /// The per-user data root the settings live under (the launcher's own <c>settings.json</c> sits in <c>&lt;root&gt;/world-domination.ultima</c>),
    /// or null when the OS gives no usable per-user folder.
    /// </summary>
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
