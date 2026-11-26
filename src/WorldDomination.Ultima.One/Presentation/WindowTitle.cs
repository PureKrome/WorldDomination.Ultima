using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The game window's title (host-only text, D3; owner pick #181): the app name and, after a dash, where the player is. It names no video
/// adapter or slot. <see cref="Of"/> works it out from the live scene, so the host only has to show it after each drawn frame (#184).
/// </summary>
public static class WindowTitle
{
    /// <summary>The app name, the whole title before GEN starts.</summary>
    public const string AppName = "WorldDomination Ultima I";

    /// <summary>The stage names.</summary>
    public const string MainMenu = "Main Menu", CharacterSelection = "Character Selection", CharacterGeneration = "Character Generation",
        CharacterReplacement = "Character Replacement", SaveError = "Save Error", Overworld = "Overworld", Town = "Town", Castle = "Castle",
        Dungeon = "Dungeon", Space = "Space", Mondain = "Mondain";

    /// <summary>The title for a stage.</summary>
    /// <param name="stage">One of the stage names.</param>
    /// <returns>The app name, a dash and the stage.</returns>
    public static string For(string stage) => $"{AppName} - {stage}";

    /// <summary>The title when a stage's files could not be loaded.</summary>
    /// <param name="stage">One of the stage names.</param>
    /// <returns>The stage title with "(asset load error)".</returns>
    public static string LoadError(string stage) => $"{For(stage)} (asset load error)";

    /// <summary>The stage name of an OUT zone.</summary>
    /// <param name="zone">The zone.</param>
    /// <returns>Overworld, Town, Castle or Dungeon.</returns>
    internal static string ZoneStage(OutZone zone) => zone switch
    {
        OutZone.Town => Town,
        OutZone.Castle => Castle,
        OutZone.Dungeon => Dungeon,
        _ => Overworld
    };

    /// <summary>
    /// The title for what the scene shows now: a SPACE or MONDAIN trip while one is pending (or its load error), else OUT's zone, else the
    /// GEN screen, else the bare app name (the launcher intro).
    /// </summary>
    /// <param name="scene">The live scene.</param>
    /// <returns>The title.</returns>
    public static string Of(FrameScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Out is { } session)
        {
            if (session.PendingSpaceDeparture is not null)
            {
                return scene.SpaceLoadError is null ? For(Space) : LoadError(Space);
            }

            if (session.PendingMondainDeparture is not null)
            {
                return scene.MondainLoadError is null ? For(Mondain) : LoadError(Mondain);
            }

            return For(ZoneStage(session.Zone));
        }

        return scene.Gen?.Screen switch
        {
            null => AppName,
            GenScreen.MainMenu => For(MainMenu),
            GenScreen.CharacterSelection => For(CharacterSelection),
            GenScreen.Creation => For(CharacterGeneration),
            GenScreen.ReplacementSelection or GenScreen.ReplacementConfirmation => For(CharacterReplacement),
            GenScreen.SaveError => For(SaveError),
            GenScreen.OutHandoff => For(Overworld),
            _ => AppName
        };
    }
}
