namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The game window's title (host-only text, D3; owner pick #181): the app name and, after a dash, the stage the player is in. It names no
/// video adapter or slot. Every title the game sets comes from here.
/// </summary>
public static class WindowTitle
{
    /// <summary>The app name, the whole title before a stage is known.</summary>
    public const string AppName = "WorldDomination Ultima I";

    /// <summary>The stage names.</summary>
    public const string CharacterSelection = "Character Selection", CharacterGeneration = "Character Generation",
        CharacterReplacement = "Character Replacement", SaveError = "Save Error", Overworld = "Overworld", Space = "Space", Mondain = "Mondain";

    /// <summary>The title for a stage.</summary>
    /// <param name="stage">One of the stage names.</param>
    /// <returns>The app name, a dash and the stage.</returns>
    public static string For(string stage) => $"{AppName} - {stage}";

    /// <summary>The title when a stage's files could not be loaded.</summary>
    /// <param name="stage">One of the stage names.</param>
    /// <returns>The stage title with "(asset load error)".</returns>
    public static string LoadError(string stage) => $"{For(stage)} (asset load error)";
}
