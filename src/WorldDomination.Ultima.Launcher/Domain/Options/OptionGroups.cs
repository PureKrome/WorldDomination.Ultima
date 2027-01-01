namespace WorldDomination.Ultima.Launcher.Domain.Options;

/// <summary>The pages an options window splits a game's options over, so no single page lists them all.</summary>
public enum OptionGroup
{
    /// <summary>How the game starts and looks and sounds: game folder, video, window, full screen, scaling, pixel shape and volume.</summary>
    MainGame,

    /// <summary>What changes play: the fix switches and the optional extras.</summary>
    InGame
}

/// <summary>Says which <see cref="OptionGroup"/> an option belongs to. An id not listed here is an in-game option, so a new option from a game's descriptor still shows up.</summary>
public static class OptionGroups
{
    private static readonly HashSet<string> MainGameIds = new(StringComparer.Ordinal)
    {
        "gameDirectory", "video", "windowSize", "fullscreen", "scaling", "aspect", "volume", "mute"
    };

    /// <summary>The group of the option with this id.</summary>
    public static OptionGroup Of(string optionId) => MainGameIds.Contains(optionId) ? OptionGroup.MainGame : OptionGroup.InGame;

    /// <summary>The name of the page, used on its button and as its heading.</summary>
    public static string Title(OptionGroup group) => group == OptionGroup.MainGame ? "Main game settings" : "In-game settings";

    /// <summary>One line under the button saying what the page holds.</summary>
    public static string Summary(OptionGroup group) => group == OptionGroup.MainGame
        ? "Game folder, video, window size, full screen, scaling, pixel shape and sound"
        : "Fixes for the original's bugs and optional extras";
}
