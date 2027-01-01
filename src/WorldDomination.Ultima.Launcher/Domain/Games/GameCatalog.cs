namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>One row of the launcher's list. Plain data, not a plugin: a new game is a new row here and its own code beside it.</summary>
/// <param name="Id">A stable id.</param>
/// <param name="Title">The title shown to the player.</param>
/// <param name="IsPlayable">False for games that are not ported yet; those show "Coming Soon" with no settings and no start.</param>
public sealed record GameEntry(string Id, string Title, bool IsPlayable);

/// <summary>The games the launcher lists, in display order.</summary>
public static class GameCatalog
{
    public const string UltimaOneId = "ultima1";
    public const string UltimaTwoId = "ultima2";

    public static IReadOnlyList<GameEntry> Games { get; } =
    [
        new(UltimaOneId, "Ultima I: The First Age of Darkness", true),
        new("ultima1-multiplayer", "Ultima I Multiplayer", false),
        new(UltimaTwoId, "Ultima II: The Revenge of the Enchantress", true),
        new("ultima3", "Ultima III: Exodus", false),
        new("ultima4", "Ultima IV: Quest of the Avatar", false)
    ];
}
