using System.Globalization;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The in-game options overlay (U1-11): a descriptor-driven menu that pauses the game while it is open. It holds no drawing;
/// <see cref="FrameComposer"/> draws it from <see cref="Rows"/>. Opening calls <see cref="GameRunner.Pause"/> and closing calls
/// <see cref="GameRunner.Resume"/>, so every clock and the idle "Pass" poll count stand still while it is up. Each change is written at once
/// through <see cref="SettingsWriter"/> (the default is stored as a missing value, as the launcher does) and then handed to the
/// <see cref="OverlayApplier"/>. An option that is <see cref="OptionScope.LauncherOnly"/>, or a folder, is shown greyed and cannot be changed here.
/// </summary>
public sealed partial class GameOverlay
{
    /// <summary>The note on a line that only the launcher can change.</summary>
    public const string LauncherNote = "change from the launcher";

    /// <summary>The note on a saved line that the running game does not use yet.</summary>
    public const string RestartNote = "applies on restart";

    /// <summary>The option ids of the two notebook pages (enhancements 6 and 8).</summary>
    public const string DungeonMapId = "dungeonMap", QuestLogId = "questLog";

    /// <summary>The option id that lets the dungeon map show what the game hides (unfound secret doors, monsters on explored cells).</summary>
    public const string MapRevealsId = "mapReveals";

    /// <summary>The option id of free turning: turning in a dungeon leaves the monsters waiting (opt-in, U1-12).</summary>
    public const string FreeTurningId = "freeTurning";

    /// <summary>The option ids of the side panel's turn counter and overworld coordinates lines (owner request, 2026-11-27).</summary>
    public const string TurnCountId = "turnCount", CoordinatesId = "coordinates";

    private readonly GameRunner _runner;
    private readonly OptionsDescriptor? _descriptor;
    private readonly SettingsWriter _writer;
    private readonly OverlayApplier _applier;
    private readonly Dictionary<string, OptionValue?> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, OptionValue?> _running = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _pendingRestart = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes a new instance of the <see cref="GameOverlay"/> class.</summary>
    /// <param name="runner">The runner that is paused while the overlay is open.</param>
    /// <param name="descriptor">The parsed options descriptor; an invalid one shows its first error in place of the options.</param>
    /// <param name="settingsText">The text of the game's <c>settings.json</c>, or null when there is none.</param>
    /// <param name="commandLine">Values given on the command line for this run, or null.</param>
    /// <param name="writer">Saves each change.</param>
    /// <param name="applier">Makes the running game use a changed value; null means every change applies on restart.</param>
    public GameOverlay(
        GameRunner runner,
        DescriptorResult descriptor,
        string? settingsText,
        IReadOnlyDictionary<string, OptionValue>? commandLine,
        SettingsWriter writer,
        OverlayApplier? applier = null)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        ArgumentNullException.ThrowIfNull(descriptor);
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _applier = applier ?? new OverlayApplier();
        if (descriptor is DescriptorResult.Valid valid)
        {
            _descriptor = valid.Descriptor;
            var effective = EffectiveSettings.Resolve(valid.Descriptor, settingsText, commandLine);
            foreach (var option in valid.Descriptor.Options)
            {
                _values[option.Id] = _running[option.Id] = effective[option.Id].Value;
            }
        }
        else if (descriptor is DescriptorResult.Invalid invalid)
        {
            Unavailable = $"Options are not available: {invalid.Errors.FirstOrDefault() ?? "the options descriptor is not valid."}";
        }
    }

    /// <summary>Gets a value indicating whether the overlay is open (the game is paused).</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Gets a number that changes whenever what the overlay shows changes, so a host redraws only then.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the reason the options cannot be shown, or null when they can.</summary>
    public string? Unavailable { get; }

    /// <summary>Gets the index of the selected line.</summary>
    public int Selected { get; private set; }

    /// <summary>Gets the line under the options: the last save result, or empty.</summary>
    public string Status { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether <see cref="Status"/> reports a failure.</summary>
    public bool StatusIsError { get; private set; }

    /// <summary>
    /// Gets or sets the save slots the "Save slots" page reads (auto-decision #163). Null hides the page. Opening or browsing the page only
    /// reads: <see cref="PlayerSlotStorage.ReadSummary"/> writes nothing.
    /// </summary>
    public PlayerSlotStorage? Slots { get; set; }

    /// <summary>
    /// Gets or sets the scene the "Dungeon map" and "Quest log" pages read (auto-decision #164): they show the running OUT session's
    /// notebook and never change it. Null, or a scene with no OUT session, shows both pages empty.
    /// </summary>
    public FrameScene? Scene { get; set; }

    /// <summary>Gets a value indicating whether the "Dungeon map" page is available (the <c>dungeonMap</c> option is on).</summary>
    public bool DungeonMapEnabled => IsOn(DungeonMapId);

    /// <summary>Gets a value indicating whether the "Quest log" page is available (the <c>questLog</c> option is on).</summary>
    public bool QuestLogEnabled => IsOn(QuestLogId);

    /// <summary>Gets a value indicating whether the dungeon map also shows unfound secret doors and the monsters on explored cells (<c>mapReveals</c>).</summary>
    public bool MapRevealsEnabled => IsOn(MapRevealsId);

    /// <summary>Gets a value indicating whether free turning is on (the <c>freeTurning</c> option).</summary>
    public bool FreeTurningEnabled => IsOn(FreeTurningId);

    /// <summary>Gets a value indicating whether the side panel shows the turn counter (the <c>turnCount</c> option is on).</summary>
    public bool TurnCountEnabled => IsOn(TurnCountId);

    /// <summary>Gets a value indicating whether the side panel shows the overworld coordinates (the <c>coordinates</c> option is on).</summary>
    public bool CoordinatesEnabled => IsOn(CoordinatesId);

    /// <summary>Gets the pages Tab cycles through, in order: the options, then each page that is available.</summary>
    public IReadOnlyList<OverlayPage> Pages
    {
        get
        {
            List<OverlayPage> pages = [OverlayPage.Options];
            if (HasCreationPage)
            {
                pages.Add(OverlayPage.CreationInfo);
            }

            if (Slots is not null)
            {
                pages.Add(OverlayPage.SaveSlots);
            }

            if (DungeonMapEnabled)
            {
                pages.Add(OverlayPage.DungeonMap);
            }

            if (QuestLogEnabled)
            {
                pages.Add(OverlayPage.QuestLog);
            }

            if (HasCharacterPage)
            {
                pages.Add(OverlayPage.EditCharacter);
            }

            return pages;
        }
    }

    /// <summary>Gets the page Tab goes to next.</summary>
    public OverlayPage NextPage => Step(1);

    /// <summary>Gets the first line of the "Quest log" shown at the top of its window.</summary>
    public int QuestScroll { get; private set; }

    /// <summary>Gets the page the overlay shows.</summary>
    public OverlayPage Page { get; private set; }

    /// <summary>Gets the selected slot on the "Save slots" page, 1 to <see cref="PlayerSlotStorage.SlotCount"/>.</summary>
    public int SelectedSlot { get; private set; } = 1;

    /// <summary>Gets the slot summaries read when the "Save slots" page was last shown, empty until then.</summary>
    public IReadOnlyList<SlotSummary> SlotSummaries { get; private set; } = [];

    /// <summary>Gets the option lines in descriptor order.</summary>
    public IReadOnlyList<OverlayRow> Rows => _descriptor is null ? [] : [.. _descriptor.Options.Select(Row)];

    /// <summary>Opens the overlay and pauses the game. Opening twice is harmless.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        Page = HasCreationPage ? OverlayPage.CreationInfo : OverlayPage.Options;
        CreationStat = Creation?.SelectedAttributeIndex ?? 0;
        QuestScroll = 0;
        Status = string.Empty;
        StatusIsError = false;
        Version++;
        _runner.Pause();
    }

    /// <summary>Closes the overlay and resumes the game, with no catch-up for the time spent open.</summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Version++;
        _runner.Resume();
        _runner.RedrawScene(); // The frame shows what changed while the overlay was up (edits, options).
    }

    /// <summary>Handles a key-down while the overlay is open. The overlay takes every key, so this always returns true.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True.</returns>
    public bool PressKey(HostKeyEvent key)
    {
        if (key.Bare is HostKey.Tab or HostKey.PageDown or HostKey.PageUp && Pages.Count > 1)
        {
            GoToPage(Step(key.Bare == HostKey.PageUp ? -1 : 1));
            return true;
        }

        if (Page == OverlayPage.SaveSlots)
        {
            return PressSlotKey(key);
        }

        if (Page is OverlayPage.DungeonMap or OverlayPage.QuestLog)
        {
            return PressNotebookKey(key);
        }

        if (Page == OverlayPage.CreationInfo)
        {
            return PressCreationKey(key);
        }

        if (Page == OverlayPage.EditCharacter)
        {
            return PressCharacterKey(key);
        }

        int count = _descriptor?.Options.Count ?? 0;
        switch (key.Bare)
        {
            case HostKey.Escape:
                Close();
                return true;
            case HostKey.Up when count > 0:
                Selected = (Selected + count - 1) % count;
                break;
            case HostKey.Down when count > 0:
                Selected = (Selected + 1) % count;
                break;
            case HostKey.Left when count > 0:
                Change(-1);
                break;
            case HostKey.Right or HostKey.Enter when count > 0:
                Change(1);
                break;
            default:
                return true;
        }

        Version++;
        return true;
    }

    // Tab, Page Down and Page Up switch between the options and the "Save slots" page. Each time the page is shown the slots are read again.
    private void GoToPage(OverlayPage page)
    {
        Page = page;
        QuestScroll = 0;
        CreationStat = Creation?.SelectedAttributeIndex ?? 0;
        if (page == OverlayPage.SaveSlots)
        {
            SlotSummaries = [.. Enumerable.Range(1, PlayerSlotStorage.SlotCount).Select(Slots!.ReadSummary)];
        }

        Version++;
    }

    // The page a step away in the cycle; the options page when the current one is no longer available.
    private OverlayPage Step(int direction)
    {
        var pages = Pages;
        int at = pages.ToList().IndexOf(Page);
        return at < 0 ? OverlayPage.Options : pages[(at + direction + pages.Count) % pages.Count];
    }

    private bool IsOn(string optionId) => _values.TryGetValue(optionId, out var value) && value is OptionValue.Bool { Value: true };

    // The notebook pages only read: Escape closes, and the quest log scrolls with Up and Down.
    private bool PressNotebookKey(HostKeyEvent key)
    {
        switch (key.Bare)
        {
            case HostKey.Escape:
                Close();
                return true;
            case HostKey.Up when Page == OverlayPage.QuestLog:
                QuestScroll = Math.Max(0, QuestScroll - 1);
                break;
            case HostKey.Down when Page == OverlayPage.QuestLog:
                QuestScroll = Math.Min(Math.Max(0, OverlayNotebook.QuestLines(Scene?.Out).Count - OverlayNotebook.QuestWindow), QuestScroll + 1);
                break;
            default:
                return true;
        }

        Version++;
        return true;
    }

    private bool PressSlotKey(HostKeyEvent key)
    {
        switch (key.Bare)
        {
            case HostKey.Escape:
                Close();
                return true;
            case HostKey.Up:
                SelectedSlot = (SelectedSlot + PlayerSlotStorage.SlotCount - 2) % PlayerSlotStorage.SlotCount + 1;
                break;
            case HostKey.Down:
                SelectedSlot = SelectedSlot % PlayerSlotStorage.SlotCount + 1;
                break;
            case >= HostKey.D1 and <= HostKey.D4:
                SelectedSlot = key.Bare - HostKey.D0;
                break;
            default:
                return true;
        }

        Version++;
        return true;
    }

    // The overlay edits no folder: a game directory cannot be swapped mid-game (enhancements.md, game-specific options).
    private static bool IsInert(OptionDescriptor option) => option.Scope == OptionScope.LauncherOnly || option.Kind == OptionKind.Folder;

    private static string ValueText(OptionDescriptor option, OptionValue? value) => value switch
    {
        OptionValue.Bool flag => flag.Value ? "On" : "Off",
        OptionValue.Int number => number.Value.ToString(CultureInfo.InvariantCulture),
        OptionValue.Text text when option.Kind == OptionKind.Choice =>
            option.Choices?.FirstOrDefault(choice => string.Equals(choice.Value, text.Value, StringComparison.OrdinalIgnoreCase))?.Label ?? text.Value,
        OptionValue.Text text => text.Value,
        _ => "(automatic)"
    };

    private static OptionValue? Next(OptionDescriptor option, OptionValue? current, int direction) => (option.Kind, current) switch
    {
        (OptionKind.Bool, OptionValue.Bool flag) => new OptionValue.Bool(!flag.Value),
        (OptionKind.Choice, OptionValue.Text text) when option.Choices is { Count: > 0 } choices => NextChoice(choices, text.Value, direction),
        (OptionKind.Int, OptionValue.Int number) when option.Min is { } min && option.Max is { } max =>
            new OptionValue.Int(Math.Clamp(number.Value + direction, min, max)),
        _ => null
    };

    private static OptionValue.Text NextChoice(IReadOnlyList<OptionChoice> choices, string current, int direction)
    {
        int index = 0;
        for (int i = 0; i < choices.Count; i++)
        {
            if (string.Equals(choices[i].Value, current, StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        return new OptionValue.Text(choices[(index + direction + choices.Count) % choices.Count].Value);
    }

    private OverlayRow Row(OptionDescriptor option)
    {
        bool inert = IsInert(option);
        string note = inert ? LauncherNote : _pendingRestart.Contains(option.Id) ? RestartNote : string.Empty;
        return new OverlayRow(option.Label, ValueText(option, _values[option.Id]), !inert, note);
    }

    private void Change(int direction)
    {
        var option = _descriptor!.Options[Selected]; // Only called when the descriptor has options.
        if (IsInert(option))
        {
            SetStatus("Change this from the launcher.", isError: false);
            return;
        }

        var current = _values[option.Id];
        if (Next(option, current, direction) is { } next && !next.Equals(current))
        {
            Commit(option, next);
        }
    }

    // Saved at once. A default is stored as a missing value (the launcher does the same), so a later descriptor default change is followed.
    private void Commit(OptionDescriptor option, OptionValue next)
    {
        OptionValue? stored = next.Equals(option.Default) ? null : next;
        var result = _writer.Write(_descriptor!, new Dictionary<string, OptionValue?> { [option.Id] = stored });
        if (result is WriteResult.Failed failed)
        {
            SetStatus($"Could not save: {failed.Reason}", isError: true);
            return;
        }

        _values[option.Id] = next;
        var outcome = _applier.Apply(option.Id, stored);
        if (outcome == OptionApplyOutcome.AppliesOnRestart && !next.Equals(_running[option.Id]))
        {
            _pendingRestart.Add(option.Id);
        }
        else
        {
            _pendingRestart.Remove(option.Id);
        }

        SetStatus("Saved.", isError: false);
    }

    private void SetStatus(string text, bool isError)
    {
        Status = text;
        StatusIsError = isError;
    }
}
