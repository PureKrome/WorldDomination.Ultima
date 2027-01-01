namespace WorldDomination.Ultima.Launcher.Domain.Detection;

/// <summary>Where the launcher got a game folder from.</summary>
public enum FolderSource
{
    /// <summary>The player chose it (the game's <c>settings.json</c>).</summary>
    Chosen,
    Steam,
    Gog
}

/// <summary>A game folder and where it came from.</summary>
public sealed record GameFolder(string Path, FolderSource Source)
{
    /// <summary>The source as shown to the player.</summary>
    public string SourceText => Source switch
    {
        FolderSource.Chosen => "chosen in Settings",
        FolderSource.Steam => "found in Steam",
        _ => "found in GOG"
    };
}

/// <summary>What the machine can tell the launcher about installs. The real one reads the Windows registry; tests use a fake.</summary>
public interface IInstallSources
{
    /// <summary>The Steam install folder, or null when Steam is not installed or this OS is not supported yet.</summary>
    string? SteamPath();

    /// <summary>The GOG games from the registry (empty when GOG is not installed or this OS is not supported yet).</summary>
    IReadOnlyList<GogGame> GogGames();
}

/// <summary>Which game to look for in Steam and GOG: the Steam app id and how the game is named in the GOG registry.</summary>
public sealed record GameInstall(int SteamAppId, Func<string?, bool> IsGogName)
{
    public static GameInstall UltimaOne { get; } = new(SteamLocator.UltimaOneAppId, GogLocator.IsUltimaOne);

    public static GameInstall UltimaTwo { get; } = new(SteamLocator.UltimaTwoAppId, GogLocator.IsUltimaTwo);
}

/// <summary>The folder precedence of decisions U1-10 and U2-L4: the player's choice, then Steam, then GOG.</summary>
public static class GameFolderResolver
{
    public static GameFolder? Resolve(string? chosenFolder, IInstallSources sources) => Resolve(chosenFolder, sources, GameInstall.UltimaOne);

    public static GameFolder? Resolve(string? chosenFolder, IInstallSources sources, GameInstall install)
    {
        if (!string.IsNullOrWhiteSpace(chosenFolder))
        {
            return new GameFolder(chosenFolder, FolderSource.Chosen);
        }

        string? steam = SteamLocator.Find(sources.SteamPath(), install.SteamAppId);
        if (steam is not null)
        {
            return new GameFolder(steam, FolderSource.Steam);
        }

        string? gog = GogLocator.Find(sources.GogGames(), install.IsGogName);
        return gog is null ? null : new GameFolder(gog, FolderSource.Gog);
    }
}
