namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The per-OS default Steam install and Ultima II folders.</summary>
public static class SteamDefaults
{
    public const string GameFolderName = "Ultima II";

    /// <summary>The usual Steam install folders for the OS, most likely first.</summary>
    public static IReadOnlyList<string> SteamRoots(GameFolderEnvironment environment) => environment.Platform switch
    {
        SettingsPlatform.Windows => Under(environment.ProgramFilesX86, "Steam"),
        SettingsPlatform.MacOs => Under(environment.Home, "Library", "Application Support", "Steam"),
        _ => [.. Under(environment.Home, ".steam", "steam"), .. Under(environment.Home, ".local", "share", "Steam")]
    };

    /// <summary>The Ultima II folder inside each default Steam install, in the order of <see cref="SteamRoots"/>.</summary>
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
