using System.Text.RegularExpressions;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>
/// Finds Ultima I in a Steam install: Steam's own folder is the first library, <c>libraryfolders.vdf</c> lists the others, and the game is the library
/// that holds the game's <c>appmanifest_&lt;appid&gt;.acf</c>; its <c>installdir</c> names the folder under <c>steamapps\common</c>.
/// </summary>
public static class SteamLocator
{
    /// <summary>
    /// The Steam app id of "Ultima™ I: The First Age of Darkness". Read from a local Steam install (<c>appmanifest_3067480.acf</c>:
    /// <c>"name" "Ultima™ I: The First Age of Darkness"</c>, <c>"installdir" "Ultima I"</c>), not guessed.
    /// </summary>
    public const int UltimaOneAppId = 3067480;

    private const string SteamApps = "steamapps";

    private static readonly Regex PathPattern = Quoted("path");
    private static readonly Regex InstallDirectoryPattern = Quoted("installdir");

    /// <summary>The library paths listed in <c>libraryfolders.vdf</c> text (<c>"path"</c> values, backslashes unescaped).</summary>
    public static IReadOnlyList<string> ParseLibraryPaths(string vdf) =>
        [.. PathPattern.Matches(vdf).Select(match => Unescape(match.Groups[1].Value)).Where(path => path.Length > 0)];

    /// <summary>The <c>installdir</c> of an <c>appmanifest_*.acf</c> text, or null when there is none.</summary>
    public static string? ParseInstallDirectory(string acf)
    {
        var match = InstallDirectoryPattern.Match(acf);
        return match.Success && match.Groups[1].Value.Length > 0 ? Unescape(match.Groups[1].Value) : null;
    }

    /// <summary>The Ultima I folder in the Steam install at <paramref name="steamPath"/>, or null when Steam or the game is not there.</summary>
    public static string? Find(string? steamPath)
    {
        if (string.IsNullOrWhiteSpace(steamPath))
        {
            return null;
        }

        var libraries = new List<string> { steamPath };
        string vdfPath = Path.Combine(steamPath, SteamApps, "libraryfolders.vdf");
        if (TryReadText(vdfPath, out string? vdf))
        {
            libraries.AddRange(ParseLibraryPaths(vdf));
        }

        foreach (string library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string? folder = FindInLibrary(library);
            if (folder is not null)
            {
                return folder;
            }
        }

        return null;
    }

    private static string? FindInLibrary(string library)
    {
        string steamApps = Path.Combine(library, SteamApps);
        if (!TryReadText(Path.Combine(steamApps, $"appmanifest_{UltimaOneAppId}.acf"), out string? acf))
        {
            return null;
        }

        string? installDirectory = ParseInstallDirectory(acf);

        // The name comes from a file Steam writes, but never let it climb out of steamapps\common.
        if (installDirectory is null || Path.GetFileName(installDirectory) != installDirectory || installDirectory is "." or "..")
        {
            return null;
        }

        string folder = Path.Combine(steamApps, "common", installDirectory);
        return Directory.Exists(folder) ? folder : null;
    }

    private static bool TryReadText(string path, out string text)
    {
        try
        {
            if (File.Exists(path))
            {
                text = File.ReadAllText(path);
                return true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unreadable Steam file just means that library is not usable.
        }

        text = string.Empty;
        return false;
    }

    private static string Unescape(string value) => value.Replace("\\\\", "\\", StringComparison.Ordinal);

    private static Regex Quoted(string key) =>
        new($"\"{key}\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
