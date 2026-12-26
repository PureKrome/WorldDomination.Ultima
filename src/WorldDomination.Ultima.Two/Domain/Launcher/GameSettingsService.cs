using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Enhancements;

namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// Reads the game's <c>settings.json</c>. A missing, unreadable or corrupt file gives the defaults and is never changed, deleted or created.
/// </summary>
public sealed class GameSettingsService
{
    private GameSettings _settings = new();

    public GameSettingsService(ISettingsStore store, string? path)
    {
        if (path is null)
        {
            return;
        }

        try
        {
            string? text = store.Read(path);
            if (text is null)
            {
                return;
            }

            var parsed = GameSettings.TryParse(text);
            if (parsed is null || !IsUsableDirectory(parsed.GameDirectory) || !IsUsableVideo(parsed.Video))
            {
                LoadFailed = true;
                return;
            }

            _settings = parsed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LoadFailed = true;
        }
    }

    /// <summary>The settings read from the file, or the defaults.</summary>
    public GameSettings Settings => _settings;

    /// <summary>True when an existing file could not be read or parsed and the defaults were used.</summary>
    public bool LoadFailed { get; }

    /// <summary>The video adapter to use: the saved one, else the default.</summary>
    public DisplayAdapter Video => DisplayAdapters.TryParse(_settings.Video, out var adapter) ? adapter : DisplayAdapters.Default;

    /// <summary>The original-bug switches from the file: every bug stays faithful unless its fix is switched on.</summary>
    public OriginalBugs Bugs => new() { FixRaceShift = _settings.FixRaceShift == true, FixNameFirstByte = _settings.FixNameFirstByte == true, FixShopCounterWrap = _settings.FixShopCounterWrap == true, FixClericSisterTitle = _settings.FixClericSisterTitle == true, FixPubBuyGossipRoll = _settings.FixPubBuyGossipRoll == true, FixDungeonDamageSum = _settings.FixDungeonDamageSum == true, FixDungeonSpawnOnPlayer = _settings.FixDungeonSpawnOnPlayer == true, FixDungeonFrozenTimers = _settings.FixDungeonFrozenTimers == true, FixDungeonLadderSpell = _settings.FixDungeonLadderSpell == true, FixDungeonOfferLevel = _settings.FixDungeonOfferLevel == true, FixAttackSlotZero = _settings.FixAttackSlotZero == true };

    /// <summary>The optional extras from the file: each is off unless switched on.</summary>
    public GameEnhancements Enhancements => new() { ScrollHelmMap = _settings.ScrollHelmMap == true, ShowTimePeriod = _settings.ShowTimePeriod == true, ShowMaps = _settings.ShowMaps == true, ConversationLog = _settings.ConversationLog == true, ShowSpeed = _settings.ShowSpeed == true, SteadySound = _settings.SteadySound != false };

    /// <summary>The window and display choices from the file; each is the faithful default unless saved otherwise.</summary>
    public DisplaySettings Display => DisplaySettings.FromText(_settings.WindowSize, _settings.Fullscreen, _settings.Scaling, _settings.Aspect);

    /// <summary>
    /// Saves the fix switches next to the other settings. An existing file that could not be read is never replaced (its text would be lost); any other
    /// failure is reported as the message to show. Comments in a hand-edited file are not kept.
    /// </summary>
    /// <returns>Null when saved, else why it was not.</returns>
    public string? TrySaveBugs(ISettingsWriter writer, string? path, OriginalBugs bugs)
    {
        ArgumentNullException.ThrowIfNull(bugs);
        return TrySave(writer, path, _settings with { FixRaceShift = bugs.FixRaceShift, FixNameFirstByte = bugs.FixNameFirstByte, FixShopCounterWrap = bugs.FixShopCounterWrap, FixClericSisterTitle = bugs.FixClericSisterTitle, FixPubBuyGossipRoll = bugs.FixPubBuyGossipRoll, FixDungeonDamageSum = bugs.FixDungeonDamageSum, FixDungeonSpawnOnPlayer = bugs.FixDungeonSpawnOnPlayer, FixDungeonFrozenTimers = bugs.FixDungeonFrozenTimers, FixDungeonLadderSpell = bugs.FixDungeonLadderSpell, FixDungeonOfferLevel = bugs.FixDungeonOfferLevel, FixAttackSlotZero = bugs.FixAttackSlotZero });
    }

    /// <summary>Saves the optional extras next to the other settings, with the same rules as <see cref="TrySaveBugs"/>.</summary>
    /// <returns>Null when saved, else why it was not.</returns>
    public string? TrySaveEnhancements(ISettingsWriter writer, string? path, GameEnhancements enhancements)
    {
        ArgumentNullException.ThrowIfNull(enhancements);
        return TrySave(writer, path, _settings with { ScrollHelmMap = enhancements.ScrollHelmMap, ShowTimePeriod = enhancements.ShowTimePeriod, ShowMaps = enhancements.ShowMaps, ConversationLog = enhancements.ConversationLog, ShowSpeed = enhancements.ShowSpeed, SteadySound = enhancements.SteadySound });
    }

    /// <summary>Saves the window and display choices next to the other settings, with the same rules as <see cref="TrySaveBugs"/>.</summary>
    /// <returns>Null when saved, else why it was not.</returns>
    public string? TrySaveDisplay(ISettingsWriter writer, string? path, DisplaySettings display)
    {
        ArgumentNullException.ThrowIfNull(display);
        return TrySave(writer, path, _settings with { WindowSize = display.WindowSizeText, Fullscreen = display.Fullscreen, Scaling = display.ScalingText, Aspect = display.AspectText });
    }

    private string? TrySave(ISettingsWriter writer, string? path, GameSettings changed)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (path is null)
        {
            return "There is no per-user settings folder on this system, so the choice cannot be kept.";
        }

        if (LoadFailed)
        {
            return "The settings file cannot be read; fix or delete it, then try again.";
        }

        try
        {
            writer.Write(path, changed.ToJson());
            _settings = changed;
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"The settings could not be saved: {ex.Message}";
        }
    }

    /// <summary>Precedence: <c>--game-dir</c> (this run only), then the settings file, then <paramref name="defaultDirectory"/>.</summary>
    public ResolvedGameDirectory ResolveGameDirectory(string? commandLineDirectory, Func<string> defaultDirectory)
    {
        if (!string.IsNullOrWhiteSpace(commandLineDirectory))
        {
            return new(Path.GetFullPath(commandLineDirectory), GameDirectorySource.CommandLine);
        }

        return string.IsNullOrWhiteSpace(_settings.GameDirectory)
            ? new(Path.GetFullPath(defaultDirectory()), GameDirectorySource.Default)
            : new(Path.GetFullPath(_settings.GameDirectory), GameDirectorySource.Settings);
    }

    private static bool IsUsableVideo(string? video) => string.IsNullOrWhiteSpace(video) || DisplayAdapters.TryParse(video, out _);

    // A saved folder must be blank (use the default) or a full path the OS accepts; anything else counts as corrupt.
    private static bool IsUsableDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return true;
        }

        try
        {
            return Path.IsPathFullyQualified(directory) && Path.GetFullPath(directory).Length > 0;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
