using System.Text.RegularExpressions;

namespace WorldDomination.Ultima.Launcher.Domain.Detection;

/// <summary>One game from the GOG registry (<c>GOG.com\Games\&lt;id&gt;</c>: <c>gameName</c> and <c>path</c>).</summary>
public sealed record GogGame(string? Name, string? Path);

/// <summary>
/// Finds Ultima I or II among the installed GOG games. No GOG id is hard-coded because none was verified on a real GOG install; the game is recognised
/// by its registered name instead ("Ultima 1", "Ultima I", "Ultima™ I: ..."), which does not also match the other Ultimas.
/// </summary>
public static class GogLocator
{
    private static readonly Regex UltimaOnePattern = NamePattern("1|I");
    private static readonly Regex UltimaTwoPattern = NamePattern("2|II");

    /// <summary>The first installed game whose name is Ultima I and whose folder exists, or null.</summary>
    public static string? Find(IEnumerable<GogGame> games) => Find(games, IsUltimaOne);

    /// <summary>The first installed game whose name satisfies <paramref name="isGame"/> and whose folder exists, or null.</summary>
    public static string? Find(IEnumerable<GogGame> games, Func<string?, bool> isGame) =>
        games.Where(game => isGame(game.Name) && !string.IsNullOrWhiteSpace(game.Path) && Directory.Exists(game.Path))
            .Select(game => game.Path)
            .FirstOrDefault();

    /// <summary>True for "Ultima 1" / "Ultima I" titles, with or without a trademark sign or subtitle; false for II, III, IV, Ultima Online and so on.</summary>
    public static bool IsUltimaOne(string? name) => !string.IsNullOrWhiteSpace(name) && UltimaOnePattern.IsMatch(name.Trim());

    /// <summary>True for "Ultima 2" / "Ultima II" titles, with or without a trademark sign or subtitle; false for I, III, IV, Ultima Online and so on.</summary>
    public static bool IsUltimaTwo(string? name) => !string.IsNullOrWhiteSpace(name) && UltimaTwoPattern.IsMatch(name.Trim());

    private static Regex NamePattern(string numeral) =>
        new($"^Ultima\\W*(?:{numeral})(?![A-Za-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
