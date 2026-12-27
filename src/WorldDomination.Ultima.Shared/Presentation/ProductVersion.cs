using System.Reflection;

namespace WorldDomination.Ultima.Shared.Presentation;

/// <summary>
/// The release version (port addition, #307): <c>&lt;Version&gt;</c> in <c>Directory.Build.props</c> is the placeholder <c>0.0.0</c>; release CI sets the real one from the tag, and every assembly carries it as its informational
/// version. The launcher and both games show it (<c>scripts/get_release_version.ps1</c> turns the tag into it).
/// </summary>
public static class ProductVersion
{
    /// <summary>What is shown when an assembly carries no version.</summary>
    public const string Unknown = "0.0.0";

    /// <summary>Gets the version of this build, such as <c>0.1.0</c>, without any <c>+commit</c> suffix.</summary>
    public static string Current { get; } = Clean(typeof(ProductVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Strips the <c>+commit</c> suffix the SDK appends to an informational version; <see cref="Unknown"/> when nothing is left.</summary>
    /// <param name="informationalVersion">The attribute's text, or null.</param>
    /// <returns>The version as shown.</returns>
    public static string Clean(string? informationalVersion)
    {
        string text = informationalVersion ?? string.Empty;
        int plus = text.IndexOf('+', StringComparison.Ordinal);
        text = (plus < 0 ? text : text[..plus]).Trim();
        return text.Length == 0 ? Unknown : text;
    }

    /// <summary>Gets the footer text for a screen, such as <c>Version 0.1.0</c>.</summary>
    /// <param name="version">The version, normally <see cref="Current"/>.</param>
    /// <returns>The text.</returns>
    public static string Label(string version) => $"Version {version}";
}
