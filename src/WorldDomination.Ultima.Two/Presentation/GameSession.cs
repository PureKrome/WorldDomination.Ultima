using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.FinalFight;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Spells;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The host's whole game, with no window: the keyboard (<see cref="KeyReader"/>), the clock, the boot screens (<see cref="BootSession"/>), the overworld (<see cref="OverworldState"/>)
/// and the settings screen. The window calls <see cref="Press"/> for each key, <see cref="Advance"/> once per frame with the time that passed, and shows <see cref="Pixels"/>.
/// The game's pace is the original's: each wait round of the boot code takes <see cref="BootSession.RoundMicroseconds"/>, which <see cref="BootTiming"/> calibrates to the Steam DOSBox
/// speed (<c>cycles=500</c>); rounds that only poll the keyboard run once per frame.
/// </summary>
public sealed class GameSession
{
    /// <summary>The most time one <see cref="Advance"/> catches up, so a stalled window does not run the intro for a minute at once.</summary>
    public const double MaximumCatchUpMicroseconds = 250_000;

    private const int MessageColumn = 0;
    private const int DeathRow = 23; // draw_status_panel (50f9) ends with set_cursor_xy DI=0, SI=0x17.
    private const string DeathLead = "\r\r\r"; // print_inline_text 0c82: 8d 8d 8d 00, three CRs (0x8d masked to 0x0d).
    private const string IsDeadText = " IS DEAD!\r"; // print_inline_text 0c8c: 20 49 53 20 44 45 41 44 21 8d 00.

    private readonly IPlayerFile _playerFile;
    private readonly IGameFileStore _store;
    private readonly Func<string, byte[]?> _readPicture;
    private readonly TileSet _tiles;
    private readonly Func<OriginalBugs, string?> _saveBugs;
    private readonly CgaVideo _video = new();
    private readonly ScreenComposer _composer = new();
    private readonly TextScreen _worldText = new();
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
    private IRandomByte _random;
    private bool _awaitingAttackDirection;
    private bool _awaitingSpellDigit;
    private bool _awaitingFireDirection;
    private MinaxDeath? _ending;
    private byte[][] _endingFrames = [];
    private int _endingFrame;
    private byte[]? _endingView;
    private bool _endingScrolling;

    // The host's frame is the smallest step of the ending: the original's per-pass time (stamping, redraw, sound 5ed7) is not modelled, only its delay_loop (EndingTiming).
    private const double EndingStepFloorMicroseconds = 1_000_000.0 / 60;

    private const byte AttackKey = (byte)'A';
    private const byte CastKey = (byte)'C';
    private const byte MagicKey = (byte)'M';
    private const byte FireKey = (byte)'F';
    private const byte LastTownMap = 3;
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
        Message,
    }

    /// <summary>Starts the game at the first intro page.</summary>
    /// <param name="playerFile">The <c>PLAYER</c> file.</param>
    /// <param name="store">The map, monster, talk and <c>PLAYER</c> files for the overworld.</param>
    /// <param name="readPicture">Reads a picture file by name (for example <c>PICDRA</c>) from the game folder, or null when it cannot be read.</param>
    /// <param name="tiles">The tile bitmaps.</param>
    /// <param name="bugs">The fix switches.</param>
    /// <param name="saveBugs">Keeps the switches when the settings screen changes one; returns null or the message to show.</param>
    public GameSession(
        IPlayerFile playerFile,
        IGameFileStore store,
        Func<string, byte[]?> readPicture,
        TileSet tiles,
        OriginalBugs bugs,
        Func<OriginalBugs, string?> saveBugs,
        IRandomByte? random = null)
    {
        _random = random ?? SeededRandom();
        _playerFile = playerFile ?? throw new ArgumentNullException(nameof(playerFile));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _readPicture = readPicture ?? throw new ArgumentNullException(nameof(readPicture));
        _tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
        _bugs = bugs ?? throw new ArgumentNullException(nameof(bugs));
        _saveBugs = saveBugs ?? throw new ArgumentNullException(nameof(saveBugs));
        _keys = new KeyReader(_speed);
        _boot = new BootSession(playerFile, _speed, bugs);
        Render();
    }

    private GameSession(IReadOnlyList<string> lines)
    {
        _playerFile = null!;
        _store = null!;
        _readPicture = null!;
        _tiles = null!;
        _saveBugs = null!;
        _bugs = OriginalBugs.Faithful;
        _random = SeededRandom();
        _keys = new KeyReader(_speed);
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

    /// <summary>True while the settings screen is open.</summary>
    public bool SettingsOpen => _settings is not null;

    /// <summary>The frame to show: 320 x 200 opaque ARGB, row by row.</summary>
    public int[] Pixels => _composer.Pixels;

    /// <summary>The boot code's phase while the game is at the intro, title or character screens, else <see cref="BootPhase.Playing"/>.</summary>
    public BootPhase Phase => _stage == Stage.Boot ? _boot.Phase : BootPhase.Playing;

    /// <summary>The world, once a character was loaded and the map read.</summary>
    public OverworldState? World => _world;

    private bool QuitOnKey { get; }

    /// <summary>A screen of lines (40 columns, 25 rows) that closes on a key and asks the host to exit: the game cannot start.</summary>
    public static GameSession Unavailable(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return new GameSession(lines);
    }

    /// <summary>Opens the settings screen, or closes it when it is open. The game is paused while it is open.</summary>
    public void ToggleSettings()
    {
        if (QuitOnKey)
        {
            return;
        }

        if (_settings is null)
        {
            _settings = new SettingsScreen(_bugs, _saveBugs);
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
        if (_settings is not null || QuitOnKey)
        {
            return;
        }

        try
        {
            switch (_stage)
            {
                case Stage.Boot:
                    RunBoot(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
                    break;
                case Stage.World:
                    RunWorld();
                    break;
                case Stage.Ending:
                    RunEnding(Math.Min(elapsed.TotalMicroseconds, MaximumCatchUpMicroseconds));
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

        Render();
    }

    private void CloseSettings()
    {
        _bugs = _settings!.Bugs;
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
        _stage = Stage.World;
        _worldText.Reset();
    }

    private void RunWorld()
    {
        var world = _world!;
        byte? key = _keys.Read();
        if (key is null)
        {
            return;
        }

        // A)ttack waits for its direction key (2362). The original gives up after 65536 empty polls and ends the command; the port waits for a key and
        // takes any key that is not a direction as giving up (the turn still passes, as at 0a30). Maps 4 and 5 are not ported (docs/exe/ULTIMAII-combat.md).
        if (_awaitingAttackDirection)
        {
            _awaitingAttackDirection = false;
            var target = ToDirection(key.Value);
            if (target is not null && world.MapNumber <= LastTownMap)
            {
                var step = PlayerAttack.Attack(world, target.Value, _random);

                // 2ccd: killing Minax calls 72a0, which never comes back to the turn (0a33); nothing else of the kill is done.
                if (step.Events.Any(e => e.Kind == CombatEventKind.MinaxKilled))
                {
                    StartEnding(world);
                    return;
                }
            }

            FinishTurn(world);
            return;
        }

        // F)ire needs the ship avatar (35c9-35d0; any other avatar answers WHAT? and the turn passes) and then a direction key (2362), as A)ttack does.
        if (_awaitingFireDirection)
        {
            _awaitingFireDirection = false;
            var shot = ToDirection(key.Value);
            if (shot is not null)
            {
                ShipFire.Fire(world, shot.Value, _random);
            }

            FinishTurn(world);
            return;
        }

        // M)agic waits for a digit (2028 ignores every other key); the digit becomes the readied spell. The texts are not shown yet.
        if (_awaitingSpellDigit)
        {
            if (key >= (byte)'0' && key <= (byte)'9')
            {
                _awaitingSpellDigit = false;
                SpellCasting.ReadySpell(world, key.Value - (byte)'0');
                FinishTurn(world);
            }

            return;
        }

        if (key == AttackKey)
        {
            _awaitingAttackDirection = world.MapNumber <= LastTownMap;
            return;
        }

        if (key == FireKey && world.MapNumber <= LastTownMap)
        {
            if (ShipFire.CanFire(world))
            {
                _awaitingFireDirection = true;
            }
            else
            {
                FinishTurn(world);
            }

            return;
        }

        if (key == MagicKey && world.MapNumber <= LastTownMap)
        {
            _awaitingSpellDigit = true;
            return;
        }

        // C)ast outside the tower and the dungeon uses a charge and fails; every outcome ends the turn (the texts and tones are not shown yet).
        if (key == CastKey && world.MapNumber <= LastTownMap)
        {
            SpellCasting.Cast(world);
            FinishTurn(world);
            return;
        }

        // The step commands, A)ttack, F)ire, M)agic and C)ast are the only commands wired so far; every other command is ignored (docs/exe/ULTIMAII-commands.md, ledger).
        var direction = ToDirection(key.Value);
        if (direction is null)
        {
            return;
        }

        var result = world.Step(direction.Value);
        if (result.Outcome == StepOutcome.Faulted)
        {
            ShowFault(result.Fault!);
            return;
        }

        if (result.Outcome == StepOutcome.Died)
        {
            ShowDeath(world);
            return;
        }

        FinishTurn(world);
    }

    private static Direction? ToDirection(byte key) => key switch
    {
        KeyReader.North => Direction.North,
        KeyReader.South => Direction.South,
        KeyReader.East => Direction.East,
        KeyReader.West => Direction.West,
        _ => null,
    };

    // player_dies (0c62): draw_status_panel (0c7f) leaves the cursor at column 0, row 23; print_inline_text (0c82) prints three CRs, which scroll the
    // text window three times; print_player_name (507a) then " IS DEAD!" and a CR (0c8c), a fourth scroll. The name is at most 14 characters, so the
    // panel width of 29 ([31]=0x1d) never wraps it and the 40-column model is equivalent.
    private void ShowDeath(OverworldState world)
    {
        _stage = Stage.Dead;
        _worldText.SetCursor(MessageColumn, DeathRow);
        _worldText.Print(DeathLead + world.ToPlayerRecord().Name + IsDeadText);
    }

    // 72a0-740a (docs/exe/ULTIMAII-finalfight.md). MinaxDeath.Run does the whole sequence at once; the host plays it back in the original's order: the death text, 64 redraws
    // (a view snapshot per pass), then YOU FEEL A STRANGE FORCE! and the closing text, then the endless scroll, which accepted decision U2-F1 ends on a key (back to the title).
    // The text starts from row 23 (the row draw_status_panel leaves the cursor on, as for the death text): its first CR scrolls the window. MAPX30 unreadable: WRONG DISK.
    private void StartEnding(OverworldState world)
    {
        _endingView = SnapshotView(world);
        var frames = new List<byte[]>();
        _ending = MinaxDeath.Run(world, _random, () => frames.Add(SnapshotView(world)));
        _endingFrames = [.. frames];
        _endingFrame = 0;
        _endingScrolling = false;
        _budget = 0;
        _stage = Stage.Ending;
        _awaitingAttackDirection = false;
        _worldText.SetCursor(MessageColumn, DeathRow);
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
        while (!_endingScrolling && _endingFrame < _endingFrames.Length)
        {
            double pass = Math.Max(EndingStepFloorMicroseconds, EndingTiming.PassMicroseconds(_speed));
            if (_budget < pass)
            {
                return;
            }

            _budget -= pass;
            _endingView = _endingFrames[_endingFrame++];
        }

        if (!_endingScrolling)
        {
            if (ending.Fault is not null)
            {
                ShowFault(ending.Fault);
                return;
            }

            _worldText.Print(MinaxDeath.StrangeForceText + MinaxDeath.ClosingText);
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
            _endingView = null;
        }
    }

    // 0a33-0c5f: the monsters act (maps 0-3), then the turn tail. The texts of the monster events are not shown yet (the wording is verified in docs/exe/ULTIMAII-combat.md; showing it is left to the host work).
    private void FinishTurn(OverworldState world)
    {
        if (world.MapNumber <= LastTownMap && MonsterTurn.Run(world, _random).Died)
        {
            ShowDeath(world);
            return;
        }

        var fault = world.EndTurn();
        world.RefreshView();
        if (fault is not null)
        {
            ShowFault(fault);
        }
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
        _ending = null;
        _endingView = null;
        _message = null;
        _stage = Stage.Boot;
        _budget = 0;
        _keys.Clear();
        _boot = new BootSession(_playerFile, _speed, _bugs);
        _boot.Step(BootSession.Escape);
    }

    private void Render()
    {
        if (_settings is not null)
        {
            _composer.Compose(DisplayMode.Text, _settings.Screen, _video);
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
                DrawView();
                _composer.Compose(DisplayMode.Cga, _worldText, _video);
                break;
            default:
                _composer.Compose(DisplayMode.Text, _message!, _video);
                break;
        }
    }

    // The host reads the picture the boot code names into video memory (docs/exe/ULTIMAII-boot.md, "Picture"); a mode change to text shows no picture.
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

    // 4aad-4ae5: each of the 20 x 10 cells is a 16 x 16 tile; a view value of 0x80 or more is skipped. The bitmap number is the value halved (the word table at DS:05b0).
    private void DrawView()
    {
        _loadedPicture = null;
        var world = _world!;
        for (int row = 0; row < OverworldState.ViewRows; row++)
        {
            for (int column = 0; column < OverworldState.ViewColumns; column++)
            {
                byte value = _stage == Stage.Ending && _endingView is { } shown ? shown[(row * OverworldState.ViewColumns) + column] : world.ViewCell(column, row);
                if (value < 0x80)
                {
                    // 4ac7 uses the byte as an offset into a table of words, so only even values are whole pointers. RefreshView yields (tile >> 1) and 0xfe, the avatar 0x78 + 2 * class and the view modes 0 and 4, all even; value >> 1 is then the table index.
                    System.Diagnostics.Debug.Assert((value & 1) == 0, "A view value is an even word-table offset.");
                    _video.DrawTile(column * TileSet.Side, row * TileSet.Side, _tiles.Bitmap(value >> 1));
                }
            }
        }
    }
}
