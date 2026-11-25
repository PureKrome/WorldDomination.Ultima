using Microsoft.Win32;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>Reads Steam and GOG install locations from the Windows registry. Elsewhere the per-OS default Steam folders are used and GOG reports nothing found.</summary>
internal sealed class RegistryInstallSources : IInstallSources
{
    private const string SteamKey = @"Software\Valve\Steam";
    private const string SteamMachineKey = @"SOFTWARE\WOW6432Node\Valve\Steam";
    private const string GogGamesKey = @"SOFTWARE\WOW6432Node\GOG.com\Games";

    public string? SteamPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            // No registry: the per-OS default Steam folders, the same ones the game uses.
            return SteamDefaults.SteamRoots(GameFolderEnvironment.Current()).FirstOrDefault(Directory.Exists);
        }

        // SteamPath uses forward slashes; GetFullPath normalises it.
        string? path = ReadValue(Registry.CurrentUser, SteamKey, "SteamPath");
        if (string.IsNullOrWhiteSpace(path))
        {
            path = ReadValue(Registry.LocalMachine, SteamMachineKey, "InstallPath");
        }

        return string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static string? ReadValue(RegistryKey root, string subKey, string name)
    {
        using var key = root.OpenSubKey(subKey);
        return key?.GetValue(name) as string;
    }

    public IReadOnlyList<GogGame> GogGames()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        using var games = Registry.LocalMachine.OpenSubKey(GogGamesKey);
        if (games is null)
        {
            return [];
        }

        var result = new List<GogGame>();
        foreach (string name in games.GetSubKeyNames())
        {
            using var game = games.OpenSubKey(name);
            result.Add(new GogGame(game?.GetValue("gameName") as string, game?.GetValue("path") as string));
        }

        return result;
    }
}
