namespace WorldDomination.Ultima.Two.Domain.Launcher;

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
