namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// The facts about the machine that decide the default Steam folders. Injectable so every OS can be tested on any host.
/// A value that is null, empty or not an absolute path is treated as not provided.
/// </summary>
/// <param name="Platform">The OS family.</param>
/// <param name="ProgramFilesX86">The <c>ProgramFilesX86</c> folder (Windows).</param>
/// <param name="Home">The user's home folder (Linux, macOS).</param>
public sealed record GameFolderEnvironment(SettingsPlatform Platform, string? ProgramFilesX86, string? Home)
{
    /// <summary>The environment of the running process.</summary>
    public static GameFolderEnvironment Current() => new(
        OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux,
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
}

/// <summary>The per-OS default Steam install and Ultima I folders (M2). Compiled into the launcher too, so both agree.</summary>
public static class SteamDefaults
{
    public const string GameFolderName = "Ultima I";

    /// <summary>The usual Steam install folders for the OS, most likely first.</summary>
    public static IReadOnlyList<string> SteamRoots(GameFolderEnvironment environment) => environment.Platform switch
    {
        SettingsPlatform.Windows => Under(environment.ProgramFilesX86, "Steam"),
        SettingsPlatform.MacOs => Under(environment.Home, "Library", "Application Support", "Steam"),
        _ => [.. Under(environment.Home, ".steam", "steam"), .. Under(environment.Home, ".local", "share", "Steam")]
    };

    /// <summary>The Ultima I folder inside each default Steam install, in the order of <see cref="SteamRoots"/>.</summary>
    public static IReadOnlyList<string> GameFolders(GameFolderEnvironment environment) =>
        [.. SteamRoots(environment).Select(root => Path.Combine(root, "steamapps", "common", GameFolderName))];

    /// <summary>The first default folder that <paramref name="exists"/>, else the first one; null when the OS gives no usable base folder.</summary>
    public static string? Resolve(GameFolderEnvironment environment, Func<string, bool> exists)
    {
        var folders = GameFolders(environment);
        return folders.FirstOrDefault(exists) ?? folders.FirstOrDefault();
    }

    private static string[] Under(string? baseFolder, params string[] parts) =>
        !string.IsNullOrWhiteSpace(baseFolder) && Path.IsPathRooted(baseFolder) ? [Path.Combine([baseFolder, .. parts])] : [];
}
