using WorldDomination.Ultima.Two.Domain.Display;
using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>What the window needs to start: the game session, or a screen of lines saying why it cannot.</summary>
internal sealed record GameStart(GameSession Session)
{
    /// <summary>The window options the window starts with: the saved ones, also when the game cannot start and only a message shows.</summary>
    public GameDisplay Display { get; init; } = new();

    private const string ExecutableName = "ULTIMAII.EXE";

    /// <summary>
    /// Checks the game folder the way <c>--check</c> does, reads the tile bitmaps from the installed <c>ULTIMAII.EXE</c> (never from a copy in the repository) and builds the session.
    /// When something is missing the session is a message screen, so the player sees the reason in the window and not only on a console that a GUI exe does not have.
    /// </summary>
    public static GameStart Create(string gameDirectory, string saveDirectory, GameSettingsService settings, string? settingsPath)
    {
        try
        {
            var start = SaveOverlayStore.SaveIsInsideGame(gameDirectory, saveDirectory)
                ? Refuse("THE SAVE FOLDER IS INSIDE THE GAME FOLDER,", "WHICH THE GAME NEVER WRITES TO. USE --SAVE-DIR.")
                : Build(gameDirectory, saveDirectory, settings, settingsPath);
            return start with { Display = settings.Display };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return Refuse(ex.Message, string.Empty) with { Display = settings.Display };
        }
    }

    private static GameStart Refuse(string first, string second) =>
        new(GameSession.Unavailable(["ULTIMA II CANNOT START", string.Empty, first, second, string.Empty, "PRESS ANY KEY TO CLOSE."]));

    private static GameStart Build(string gameDirectory, string saveDirectory, GameSettingsService settings, string? settingsPath)
    {
        var resolver = GameFileResolver.Default;
        var missing = ProofOfPurchase.FindMissing(gameDirectory, resolver);
        var problems = GameFileInspection.Inspect(gameDirectory, resolver).Problems;
        if (missing.Count > 0 || problems.Count > 0)
        {
            var lines = new List<string> { "ULTIMA II CANNOT START", string.Empty, "GAME FOLDER:", gameDirectory, string.Empty };
            lines.AddRange(missing.Select(name => $"MISSING: {name}"));
            lines.AddRange(problems.Select(file => $"{file.State.ToString().ToUpperInvariant()}: {file.Name}"));
            lines.AddRange([string.Empty, "SET THE FOLDER IN THE LAUNCHER OR WITH --GAME-DIR.", "PRESS ANY KEY TO CLOSE."]);
            return new GameStart(GameSession.Unavailable(lines));
        }

        string? exePath = resolver.Find(gameDirectory, ExecutableName);
        var tiles = exePath is null ? null : TileSet.TryRead(File.ReadAllBytes(exePath), out _);
        if (tiles is null)
        {
            return new GameStart(GameSession.Unavailable(["ULTIMA II CANNOT START", string.Empty, "THE TILE BITMAPS COULD NOT BE READ FROM", ExecutableName + ".", string.Empty, "PRESS ANY KEY TO CLOSE."]));
        }

        var store = new FileSettingsStore();
        var session = new GameSession(
            new SidecarPlayerFile(new SaveFolderPlayerFile(saveDirectory), saveDirectory),
            new SaveOverlayStore(gameDirectory, saveDirectory),
            name => ReadPicture(gameDirectory, name, resolver),
            tiles,
            settings.Bugs,
            bugs => settings.TrySaveBugs(store, settingsPath, bugs),
            enhancements: settings.Enhancements,
            saveEnhancements: enhancements => settings.TrySaveEnhancements(store, settingsPath, enhancements),
            display: settings.Display,
            saveDisplay: display => settings.TrySaveDisplay(store, settingsPath, display));
        return new GameStart(session);
    }

    private static byte[]? ReadPicture(string gameDirectory, string name, IGameFileResolver resolver)
    {
        try
        {
            string? path = resolver.Find(gameDirectory, name);
            return path is null ? null : File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return null;
        }
    }
}
