using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.FinalFight;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Spells;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation.Idle;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The host's whole game, with no window: the keyboard (<see cref="KeyReader"/>), the clock, the boot screens (<see cref="BootSession"/>), the overworld (<see cref="OverworldState"/>)
/// and the settings screen. The window calls <see cref="Press"/> for each key, <see cref="Advance"/> once per frame with the time that passed, and shows <see cref="Pixels"/>.
/// The game's pace is the original's: each wait round of the boot code takes <see cref="BootSession.RoundMicroseconds"/>, which <see cref="BootTiming"/> calibrates to the Steam DOSBox
/// speed (<c>cycles=500</c>); rounds that only poll the keyboard run once per frame.
/// </summary>
public sealed partial class GameSession
{
    /// <summary>The most time one <see cref="Advance"/> catches up, so a stalled window does not run the intro for a minute at once.</summary>
    public const double MaximumCatchUpMicroseconds = 250_000;

    private const int MessageColumn = 0;

    private readonly IPlayerFile _playerFile;
    private readonly IGameFileStore _store;
    private readonly Func<string, byte[]?> _readPicture;
    private readonly TileSet _tiles;
    private readonly Func<OriginalBugs, string?> _saveBugs;
    private readonly Func<GameEnhancements, string?> _saveEnhancements;
    private readonly Func<DisplaySettings, string?> _saveDisplay;
    private readonly CgaVideo _video = new();
    private readonly ScreenComposer _composer = new();
    private readonly TextScreen _worldText = new();
    private readonly TextScreen _status = new();
    private readonly CommandWindow _window;
    private readonly GameSpeed _speed = new();
    private readonly KeyReader _keys;
    private BootSession _boot;
    private SettingsScreen? _settings;
    private OverworldState? _world;
    private TextScreen? _message;
    private string? _loadedPicture;
    private double _budget;
    private Stage _stage = Stage.Boot;
    private OriginalBugs _bugs;
    private GameEnhancements _enhancements;
    private DisplaySettings _display;
    private IRandomByte _random;
    private MinaxDeath? _ending;
    private byte[][] _endingFrames = [];
    private int _endingFrame;
    private bool _endingScrolling;
    private bool _endingAnnounced;
    private double? _endingToneWait; // What the tones the ending is waiting for still take, set when they were asked for.

    // The host's frame is the smallest step of the ending besides its tones: the original's per-pass stamping and redraw are not modelled, only its delay_loop (EndingTiming)
    // and the tone 5ed7.
    private const double EndingStepFloorMicroseconds = 1_000_000.0 / 60;

    private const int RandomStateLength = OriginalRandom.StateLength;

    // 0112-012c seeds the six state bytes from the BIOS tick; the host uses the clock instead.
    private static OriginalRandom SeededRandom()
    {
        var seed = new byte[RandomStateLength];
        Random.Shared.NextBytes(seed);
        return new OriginalRandom(seed);
    }

    private enum Stage
    {
        Boot,
        World,
        Dead,
        Ending,
        Space,
        Wreck,
        Landing,
        Plane,
        Viewing,
        Status,
        Message,
    }

    /// <summary>Starts the game at the first intro page.</summary>
    /// <param name="playerFile">The <c>PLAYER</c> file.</param>
    /// <param name="store">The map, monster, talk and <c>PLAYER</c> files for the overworld.</param>
    /// <param name="readPicture">Reads a picture file by name (for example <c>PICDRA</c>) from the game folder, or null when it cannot be read.</param>
    /// <param name="tiles">The tile bitmaps.</param>
    /// <param name="bugs">The fix switches.</param>
    /// <param name="saveBugs">Keeps the switches when the settings screen changes one; returns null or the message to show.</param>
    /// <param name="random">The random source, or null for one seeded from the clock.</param>
    /// <param name="enhancements">The optional extras, or null for none.</param>
    /// <param name="saveEnhancements">Keeps the extras when the settings screen changes one, as <paramref name="saveBugs"/> does; null keeps them for this run only.</param>
    /// <param name="display">The window and display choices, or null for the default look.</param>
    /// <param name="saveDisplay">Keeps the choices when the settings screen changes one, as <paramref name="saveBugs"/> does; null keeps them for this run only.</param>
    public GameSession(
        IPlayerFile playerFile,
        IGameFileStore store,
        Func<string, byte[]?> readPicture,
        TileSet tiles,
        OriginalBugs bugs,
        Func<OriginalBugs, string?> saveBugs,
        IRandomByte? random = null,
        GameEnhancements? enhancements = null,
        Func<GameEnhancements, string?>? saveEnhancements = null,
        DisplaySettings? display = null,
        Func<DisplaySettings, string?>? saveDisplay = null)
    {
        _random = random ?? SeededRandom();
        _playerFile = playerFile ?? throw new ArgumentNullException(nameof(playerFile));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _readPicture = readPicture ?? throw new ArgumentNullException(nameof(readPicture));
        _tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
        _bugs = bugs ?? throw new ArgumentNullException(nameof(bugs));
        _saveBugs = saveBugs ?? throw new ArgumentNullException(nameof(saveBugs));
        _enhancements = enhancements ?? GameEnhancements.None;
        _saveEnhancements = saveEnhancements ?? (_ => null);
        _display = display ?? new DisplaySettings();
        _saveDisplay = saveDisplay ?? (_ => null);
        _keys = new KeyReader(_speed);
        _window = new CommandWindow(_worldText);
        _boot = new BootSession(playerFile, _speed, bugs, ProductVersion.Current);
        Render();
    }

    private GameSession(IReadOnlyList<string> lines, DisplaySettings? display)
    {
        _playerFile = null!;
        _store = null!;
        _readPicture = null!;
        _tiles = null!;
        _saveBugs = null!;
        _saveEnhancements = null!;
        _saveDisplay = null!;
        _display = display ?? new DisplaySettings();
        _enhancements = GameEnhancements.None;
        _bugs = OriginalBugs.Faithful;
        _random = SeededRandom();
        _keys = new KeyReader(_speed);
        _window = new CommandWindow(_worldText);
        _boot = null!;
        _stage = Stage.Message;
        _message = new TextScreen();
        for (int i = 0; i < lines.Count && i < TextScreen.Rows; i++)
        {
            _message.SetCursor(0, i);
            _message.Print(lines[i].Length > TextScreen.Columns ? lines[i][..TextScreen.Columns] : lines[i]);
        }

        QuitOnKey = true;
        Render();
    }

    /// <summary>True for a session made by <see cref="Unavailable"/>: the game could not start.</summary>
    public bool IsUnavailable => QuitOnKey;

    /// <summary>True once the player closed a message screen that has nothing to go back to.</summary>
    public bool ExitRequested { get; private set; }

    /// <summary>The game speed (Ctrl+Left and Ctrl+Right change it).</summary>
    public GameSpeed Speed => _speed;

    /// <summary>The sound-off flag, <c>[54d]</c>.</summary>
    public bool SoundOff => _keys.SoundOff;

    /// <summary>The window and display choices now in force; the host applies them whenever they change, so a choice on the settings screen takes effect at once.</summary>
    public DisplaySettings Display => _settings?.Display ?? _display;

    /// <summary>True while the settings screen is open.</summary>
    public bool SettingsOpen => _settings is not null;

    /// <summary>The frame to show: 320 x 200 opaque ARGB, row by row.</summary>
    public int[] Pixels => _composer.Pixels;

    /// <summary>The boot code's phase while the game is at the intro, title or character screens, else <see cref="BootPhase.Playing"/>.</summary>
    public BootPhase Phase => _stage == Stage.Boot ? _boot.Phase : BootPhase.Playing;

    /// <summary>One row of the text shown over the map: the command window and the status panel.</summary>
    public string TextRow(int row) => (_overlay != MapOverlay.None ? _overlayText : _stage == Stage.Status ? _status : _worldText).RowText(row);

    /// <summary>The world, once a character was loaded and the map read.</summary>
    public OverworldState? World => _world;

    private bool QuitOnKey { get; }

    /// <summary>A screen of lines (40 columns, 25 rows) that closes on a key and asks the host to exit: the game cannot start.</summary>
    public static GameSession Unavailable(IReadOnlyList<string> lines, DisplaySettings? display = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return new GameSession(lines, display);
    }

    /// <summary>Opens the settings screen, or closes it when it is open. The game is paused while it is open.</summary>
    public void ToggleSettings()
    {
        if (QuitOnKey)
        {
            return;
        }

        _overlay = MapOverlay.None;
        if (_settings is null)
        {
            _settings = new SettingsScreen(_bugs, _saveBugs, _enhancements, _saveEnhancements, _display, _saveDisplay) { AudioWorking = Speaker?.IsWorking ?? true };
        }
        else
        {
            CloseSettings();
        }

        Render();
    }

    /// <summary>A key went into the keyboard buffer (BIOS form; see <see cref="BiosKeys"/>).</summary>
    public void Press(ushort key)
    {
        if (_overlay != MapOverlay.None)
        {
            PressOverlay(key);
            Render();
            return;
        }

        if (_settings is not null)
        {
            if (_settings.Press(key))
            {
                CloseSettings();
            }

            Render();
            return;
        }

        if (QuitOnKey)
        {
            ExitRequested = true;
            return;
        }

        _keys.Enqueue(key);
    }

    /// <summary>Runs the game for the time since the last frame.</summary>
    public void Advance(TimeSpan elapsed)
    {
        if (_settings is not null || _overlay != MapOverlay.None || QuitOnKey)
        {
            return;
        }

        _speedTextLeft = Math.Max(0, _speedTextLeft - elapsed.TotalMicroseconds);
        _noSoundLeft = Math.Max(0, _noSoundLeft - elapsed.TotalMicroseconds);
        TickFlashes(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
        try
        {
            switch (_stage)
            {
                case Stage.Boot:
                    RunBoot(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.World:
                    RunWorld(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.Ending:
                    RunEnding(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.Plane:
                    RunPlane(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.Viewing:
                    RunView();
                    break;
                case Stage.Status:
                    // 48bc-48c2: any key leaves the status screen.
                    if (_keys.Read() is not null)
                    {
                        CloseZtatus();
                    }

                    break;
                case Stage.Space:
                    RunSpace(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.Landing:
                    RunLanding(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                default:
                    if (_keys.Read() is not null)
                    {
                        RestartAtTitle();
                    }

                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The character file could not be written. The original has no such case (a write error is not tested); the port says so and goes back to the title.
            ShowMessage("COULD NOT SAVE THE CHARACTER:", ex.Message, "PRESS ANY KEY");
        }

        NoteSpeedPresses();
        SaveExploredOnLeaving();
        NoteSpeakerState();
        FlushSounds();
        Render();
    }

    private void CloseSettings()
    {
        _bugs = _settings!.Bugs;
        _enhancements = _settings.Enhancements;
        _display = _settings.Display;
        if (_stage == Stage.Boot)
        {
            _boot.Bugs = _bugs;
        }

        _settings = null;
        _keys.Clear();
    }

    private void RunBoot(double microseconds)
    {
        _budget += microseconds;
        while (_boot.Phase != BootPhase.Playing && _boot.RoundMicroseconds is double round && _budget >= round)
        {
            _boot.Step(_keys.Read());
            _budget -= round;
        }

        if (_boot.Phase != BootPhase.Playing && _boot.RoundMicroseconds is null)
        {
            _budget = 0;
            _boot.Step(_keys.Read());
        }

        if (_boot.Phase == BootPhase.Playing)
        {
            EnterWorld(_boot.LoadedRecord!);
        }
    }

    // 0807-086c: the map is read and the world starts. A file that cannot be read is WRONG DISK; the original waits for ESC there, the port waits for any key and returns to the title.
    private void EnterWorld(PlayerRecord record)
    {
        var fault = OverworldState.TryStart(record, _store, out var state);
        if (fault is not null)
        {
            ShowFault(fault);
            return;
        }

        _world = state;
        LoadPeriods(state!);
        _stage = Stage.World;
        _pause = null;
        _window.Reset();
        _window.DrawStatus(state!.ToPlayerRecord());
        _cells.Reset(); // 0850.
        if ((_playerFile as SidecarPlayerFile)?.TakeRecreatedNotice() is { } notice)
        {
            _window.Print(notice); // U2-H5 (#274): PLAYER.json was unusable and has been replaced; said once, when the world starts.
        }
        if (!InDungeon)
        {
            RedrawView(); // 0864.
        }

        StartCommandLine();
    }

    // 72a0-740a (docs/ultima2/exe/ULTIMAII-finalfight.md). MinaxDeath.Run does the whole sequence at once; the host plays it back in the original's order: the death text, 64 redraws
    // (a view snapshot per pass), then YOU FEEL A STRANGE FORCE! and the closing text, then the endless scroll, which accepted decision U2-F1 ends on a key (back to the title).
    // The text goes on from the cursor, after the hit: its first CR scrolls the window. MAPX30 unreadable: WRONG DISK.
    private void StartEnding(OverworldState world)
    {
        var frames = new List<byte[]>();
        _ending = MinaxDeath.Run(world, _random, () => frames.Add(SnapshotView(world)));
        _endingFrames = [.. frames];
        _endingFrame = 0;
        _endingScrolling = false;
        _endingAnnounced = false;
        _endingToneWait = null;
        _budget = -_soundsPaceMicroseconds; // The original waits for the swing's sounds before the fight's text.
        _stage = Stage.Ending;
        _prompt = null;
        _worldText.Width = TextScreen.Columns; // 72a1: [31] = 0x28, so the status panel scrolls away with the text.
        _worldText.Print(MinaxDeath.DeathText);
        _keys.Clear();
    }

    private static byte[] SnapshotView(OverworldState world)
    {
        var view = new byte[OverworldState.ViewColumns * OverworldState.ViewRows];
        for (int row = 0; row < OverworldState.ViewRows; row++)
        {
            for (int column = 0; column < OverworldState.ViewColumns; column++)
            {
                view[(row * OverworldState.ViewColumns) + column] = world.ViewCell(column, row);
            }
        }

        return view;
    }

    private void RunEnding(double microseconds)
    {
        var ending = _ending!;
        _budget += microseconds;
        // 72df: each pass starts with the tone 5ed7 and the original waits for it, so the port's pass lasts that long too (no tone, no wait, when the sound is off).
        while (!_endingScrolling && _endingFrame < _endingFrames.Length)
        {
            if (_budget < 0)
            {
                return;
            }

            _endingToneWait ??= AskEndingTones(SpeakerSound.Sweep5ed7, 1);
            double pass = Math.Max(EndingStepFloorMicroseconds, EndingTiming.PassMicroseconds(_speed)) + _endingToneWait.Value;
            if (_budget < pass)
            {
                return;
            }

            _budget -= pass;
            _cells.Redraw(_endingFrames[_endingFrame++], _animation); // 7308.
            _endingToneWait = null;
        }

        if (!_endingScrolling)
        {
            if (ending.Fault is not null)
            {
                ShowFault(ending.Fault);
                return;
            }

            // 7335 and 734c: the warble sounds after the text and again after MAPX30 is loaded, then the closing text.
            if (!_endingAnnounced)
            {
                _endingAnnounced = true;
                _worldText.Print(MinaxDeath.StrangeForceText);
                _endingToneWait = AskEndingTones(SpeakerSound.Sweep5fa6, 2);
            }

            if (_budget < _endingToneWait!.Value)
            {
                return;
            }

            _budget -= _endingToneWait.Value;
            _worldText.Print(MinaxDeath.ClosingText);
            _endingScrolling = true;
            _keys.Clear(); // A key pressed during the fight is not an answer to the closing text.
            return;
        }

        if (_keys.Read() is not null)
        {
            RestartAtTitle();
            return;
        }

        // The original scrolls for ever (no key test); decision U2-F1 stops it on a key. Until the first step the view still shows the last stamped picture (73e1 draws after the first step).
        while (true)
        {
            double step = Math.Max(EndingStepFloorMicroseconds, EndingTiming.ScrollMicroseconds(_speed));
            if (_budget < step)
            {
                return;
            }

            _budget -= step;
            ending.ScrollStep();
            RedrawView(); // 7400.
        }
    }

    private double AskEndingTones(SpeakerSound sound, int times)
    {
        var tone = SpeakerRoutines.Play(sound, Conditions);
        for (int i = 0; i < times; i++)
        {
            Sound(tone);
        }

        // The wait is the game's pace: it keeps the original length at a slow speed whatever steadySound does to the sound (U2-H8).
        var original = SpeakerRoutines.Play(sound, OriginalConditions);
        return original.Notes.Count > 0 ? times * original.TotalMicroseconds : 0;
    }

    private void ShowFault(OverworldFault fault) => ShowMessage(BootScript.WrongDisk.TrimStart('\r', ' '), fault.FileName, "PRESS ANY KEY");

    private void ShowMessage(string first, string second, string third)
    {
        _stage = Stage.Message;
        _message = new TextScreen();
        _message.SetCursor(MessageColumn, 11);
        _message.Print(first);
        _message.SetCursor(MessageColumn, 12);
        _message.Print(second.Length > TextScreen.Columns ? second[..TextScreen.Columns] : second);
        _message.SetCursor(MessageColumn, 14);
        _message.Print(third);
    }

    // After WRONG DISK or a death the game starts over at the title: the intro, with ESC pressed (013f-0172 lead to 0242 on ESC).
    private void RestartAtTitle()
    {
        _world = null;
        _flashes.Clear();
        _pendingFlashes.Clear();
        _prompt = null;
        _pause = null;
        _ending = null;
        _message = null;
        _stage = Stage.Boot;
        _budget = 0;
        _keys.Clear();
        _boot = new BootSession(_playerFile, _speed, _bugs, ProductVersion.Current);
        _boot.Step(BootSession.Escape);
    }

    private void Render()
    {
        if (_settings is not null)
        {
            _composer.Compose(DisplayMode.Text, _settings.Screen, _video);
            return;
        }

        if (_overlay != MapOverlay.None)
        {
            RenderOverlay();
            return;
        }

        switch (_stage)
        {
            case Stage.Boot:
                LoadPicture();
                _composer.Compose(_boot.Mode, _boot.Screen, _video);
                break;
            case Stage.World:
            case Stage.Dead:
            case Stage.Ending:
            case Stage.Landing:
            case Stage.Plane:
                // In a tower or dungeon the renderer drew into video memory during the turn (6000); the picture stays until the next one.
                if (!InDungeon)
                {
                    DrawView();
                    if (_stage == Stage.World)
                    {
                        MarkWorldSeen(_world!);
                    }
                }

                ShowPeriod();
                ComposeWithFlashes(DisplayMode.Cga, _worldText);
                break;
            case Stage.Space:
            case Stage.Wreck:
            case Stage.Viewing:
                ShowPeriod();
                _composer.Compose(DisplayMode.Cga, _worldText, _video);
                break;
            case Stage.Status:
                _composer.Compose(DisplayMode.Text, _status, _video);
                break;
            default:
                _composer.Compose(DisplayMode.Text, _message!, _video);
                break;
        }
    }

    // The host reads the picture the boot code names into video memory (docs/ultima2/exe/ULTIMAII-boot.md, "Picture"); a mode change to text shows no picture.
    private void LoadPicture()
    {
        string? wanted = _boot.Mode == DisplayMode.Cga ? _boot.Picture : null;
        if (wanted == _loadedPicture)
        {
            return;
        }

        _loadedPicture = wanted;
        _video.Clear();
        if (wanted is not null && _readPicture(wanted) is { } file)
        {
            _video.LoadPicture(file);
        }
    }

    // 4aad-4ae5: the cells as they were last drawn.
    private void DrawView()
    {
        _loadedPicture = null;
        MapViewDrawer.Draw(_video, _tiles, _cells);
    }
}
