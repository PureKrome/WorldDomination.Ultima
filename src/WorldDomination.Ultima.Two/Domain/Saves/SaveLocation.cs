using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// Where the player's save folder lives by default (decisions U2-02 and U1-20): on Windows <c>&lt;Saved Games&gt;\World-Domination\Ultima2</c>, the folder
/// Windows designates for game saves; elsewhere <c>&lt;local application data&gt;/WorldDomination.Ultima/Two/Saves</c>. Per user, never beside the application and
/// never inside the installed game. <c>--save-dir</c> overrides it for one run. The settings file sits in a different per-user folder
/// (<see cref="Launcher.SettingsLocation"/>); saves are not moved there.
/// </summary>
public static class SaveLocation
{
    /// <summary>The publisher folder under Saved Games, shared by every game (decision U1-20).</summary>
    public const string PublisherFolder = "World-Domination";

    /// <summary>This game's folder under the publisher folder.</summary>
    public const string SavedGamesGameFolder = "Ultima2";

    public const string ApplicationFolder = "WorldDomination.Ultima";
    public const string GameFolder = "Two";
    public const string SavesFolder = "Saves";

    /// <summary>The single player file, <c>PLAYER</c>.</summary>
    public const string PlayerFileName = MapFileNames.Player;

    /// <summary>The per-character sidecar, the player file name plus <c>.json</c> (<c>PLAYER.json</c>), beside the player file (decision U2-H1).</summary>
    public const string SidecarFileName = PlayerFileName + ".json";

    /// <summary>
    /// The default save folder under the user's Saved Games folder, or null when that folder is not provided or is not an absolute path.
    /// </summary>
    /// <param name="savedGames">The user's Saved Games folder.</param>
    public static string? ResolveSavedGames(string? savedGames) =>
        IsUsable(savedGames) ? Path.Combine(savedGames!, PublisherFolder, SavedGamesGameFolder) : null;

    /// <summary>
    /// The default save folder under the given per-user local application data folder (hosts without a Saved Games folder), or null when that folder is not
    /// provided or is not an absolute path.
    /// </summary>
    /// <param name="localApplicationData">The user's local application data folder.</param>
    public static string? Resolve(string? localApplicationData) =>
        IsUsable(localApplicationData) ? Path.Combine(localApplicationData!, ApplicationFolder, GameFolder, SavesFolder) : null;

    /// <summary>The default save folder of the running process, or null when the OS gives no usable per-user folder.</summary>
    public static string? Current() =>
        OperatingSystem.IsWindows()
            ? ResolveSavedGames(SavedGamesFolder.Find())
            : Resolve(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    private static bool IsUsable(string? folder) => !string.IsNullOrWhiteSpace(folder) && Path.IsPathFullyQualified(folder);
}
