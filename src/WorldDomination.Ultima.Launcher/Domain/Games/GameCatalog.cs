namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>One row of the launcher's list. Plain data, not a plugin: a new game is a new row here and its own code beside it.</summary>
/// <param name="Id">A stable id.</param>
/// <param name="Title">The title shown to the player.</param>
/// <param name="IsPlayable">False for games that are not ported yet; those show "Coming Soon" with no settings and no start.</param>
/// <param name="Website">A web page where the game is played instead, or null. A row with one shows a button that opens it in place of "Coming Soon".</param>
public sealed record GameEntry(string Id, string Title, bool IsPlayable, Uri? Website = null);

/// <summary>The games the launcher lists, in display order.</summary>
public static class GameCatalog
{
    public const string UltimaOneId = "ultima1";
    public const string UltimaTwoId = "ultima2";
    public const string UltimaOneMultiplayerId = "ultima1-multiplayer";

    /// <summary>Where Ultima I Multiplayer is played: a separate codebase, hosted online.</summary>
    public static Uri UltimaOneMultiplayerWebsite { get; } = new("https://ultima-1-mp.world-domination.com.au/");

    public static IReadOnlyList<GameEntry> Games { get; } =
    [
        new(UltimaOneId, "Ultima I: The First Age of Darkness", true),
        new(UltimaOneMultiplayerId, "Ultima I Multiplayer", false, UltimaOneMultiplayerWebsite),
        new(UltimaTwoId, "Ultima II: The Revenge of the Enchantress", true),
        new("ultima3", "Ultima III: Exodus", false),
        new("ultima4", "Ultima IV: Quest of the Avatar", false)
    ];
}
