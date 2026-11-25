using System.Text.RegularExpressions;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>One game from the GOG registry (<c>GOG.com\Games\&lt;id&gt;</c>: <c>gameName</c> and <c>path</c>).</summary>
public sealed record GogGame(string? Name, string? Path);

/// <summary>
/// Finds Ultima I among the installed GOG games. No GOG id is hard-coded because none was verified on a real GOG install; the game is recognised
/// by its registered name instead ("Ultima 1", "Ultima I", "Ultima™ I: ..."), which does not also match Ultima II, III, IV and so on.
/// </summary>
public static class GogLocator
{
    /// <summary>The first installed game whose name is Ultima I and whose folder exists, or null.</summary>
    public static string? Find(IEnumerable<GogGame> games) =>
        games.Where(game => IsUltimaOne(game.Name) && !string.IsNullOrWhiteSpace(game.Path) && Directory.Exists(game.Path))
            .Select(game => game.Path)
            .FirstOrDefault();

    /// <summary>True for "Ultima 1" / "Ultima I" titles, with or without a trademark sign or subtitle; false for II, III, IV, Ultima Online and so on.</summary>
    public static bool IsUltimaOne(string? name) => !string.IsNullOrWhiteSpace(name) && UltimaOnePattern.IsMatch(name.Trim());

    private static readonly Regex UltimaOnePattern = new(
        "^Ultima\\W*(?:1|I)(?![A-Za-z0-9])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
