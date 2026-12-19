namespace WorldDomination.Ultima.Two.Domain.Launcher;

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
