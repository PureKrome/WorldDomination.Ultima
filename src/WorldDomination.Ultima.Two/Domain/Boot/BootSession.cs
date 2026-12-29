using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Creation;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>
/// The start of <c>ULTIMAII.EXE</c>: <c>start</c> (<c>0100</c>), the intro pages (<c>013e</c>), the title menu (<c>0242</c>), the demo (<c>03af</c>), the <c>P</c>
/// and <c>C</c> file screens (<c>0764</c>, <c>5400</c>) and the restart after a character is saved (<c>5a61</c>). The host calls <see cref="Step"/> once per round
/// of the original's wait loops: <see cref="DelayIndex"/> says whether the round starts with a <c>delay_loop</c>, and the key is whatever <c>get_key</c> (<c>4f4d</c>)
/// would return in that round (null when none is ready; the host owns the keyboard buffer). Nothing here reads a clock or a file picture: the host loads
/// <see cref="Picture"/> and draws <see cref="Screen"/> over it. Evidence: docs/ultima2/exe/ULTIMAII-boot.md.
/// </summary>
public sealed class BootSession
{
    /// <summary>ESC as <c>get_key</c> returns it (<c>0xff1b</c>, low byte).</summary>
    public const byte Escape = 0x1b;

    private const byte KeyDemo = (byte)'D';
    private const byte KeyPlay = (byte)'P';
    private const byte KeyCreate = (byte)'C';
    private const byte LowerA = (byte)'a';
    private const byte LowerZ = (byte)'z';
    private const byte UpperCaseMask = 0xdf;
    private const int SpeedOffset = 0x3e;
    private const int RestartColumn = 11;
    private const int RestartRow = 11;

    private readonly IPlayerFile _playerFile;
    private int _rounds;
    private int _scene;
    private readonly string? _version;

    /// <summary>Runs <c>start</c> (<c>0100</c>-<c>013b</c>) and draws the first intro page.</summary>
    /// <param name="playerFile">The <c>PLAYER</c> file.</param>
    /// <param name="speed">The game speed, which <c>start</c> resets (<c>06ac</c>) and the file reads overwrite.</param>
    /// <param name="bugs">Which original bugs are fixed; null keeps the fixable ones faithful (<see cref="OriginalBugs.Faithful"/>).</param>
    /// <param name="version">The port's release version, shown as a footer on the title screen (port addition, #307); null shows none.</param>
    public BootSession(IPlayerFile playerFile, GameSpeed speed, OriginalBugs? bugs = null, string? version = null)
    {
        ArgumentNullException.ThrowIfNull(playerFile);
        ArgumentNullException.ThrowIfNull(speed);
        _playerFile = playerFile;
        Speed = speed;
        Bugs = bugs ?? OriginalBugs.Faithful;
        _version = version;
        Start();
    }

    /// <summary>The fix switches. The settings screen may change them; a change applies to the next character form (a form already open keeps the ones it started with).</summary>
    public OriginalBugs Bugs { get; set; }

    /// <summary>Where the session is.</summary>
    public BootPhase Phase { get; private set; }

    /// <summary>The text screen: the whole screen in <see cref="DisplayMode.Text"/>, or the captions over <see cref="Picture"/> in <see cref="DisplayMode.Cga"/>.</summary>
    public TextScreen Screen { get; } = new();

    /// <summary>The video mode.</summary>
    public DisplayMode Mode { get; private set; }

    /// <summary>The picture file in video memory (<see cref="DisplayMode.Cga"/> only): the host reads its 0x4000 bytes into the two CGA banks. Null when the screen is blank.</summary>
    public string? Picture { get; private set; }

    /// <summary>The demo flag <c>[239]</c>: set by the demo; while set, the intro leads back into the demo instead of the title (<c>0238-023f</c>).</summary>
    public bool DemoFlag { get; private set; }

    /// <summary>The game speed shared with the host's key handling (Ctrl+Left and Ctrl+Right).</summary>
    public GameSpeed Speed { get; }

    /// <summary>The character read for <c>P</c>, once <see cref="Phase"/> is <see cref="BootPhase.Playing"/>.</summary>
    public PlayerRecord? LoadedRecord { get; private set; }

    /// <summary>The form while <see cref="Phase"/> is <see cref="BootPhase.CharacterGeneration"/>.</summary>
    public CharacterGeneration? Creation { get; private set; }

    /// <summary>
    /// The <c>delay_loop</c> index the next round starts with: <see cref="BootScript.WaitDelayIndex"/> in a wait, <see cref="BootScript.IntroHoldDelayIndex"/> after the
    /// intro picture (preceded by <see cref="BootScript.IntroHoldSpinCount"/> empty counts), and null when the round only polls the keyboard.
    /// </summary>
    public int? DelayIndex => Phase switch
    {
        BootPhase.IntroOrigin or BootPhase.IntroPartTwo or BootPhase.IntroPicture or BootPhase.Demo => BootScript.WaitDelayIndex,
        BootPhase.IntroHold => BootScript.IntroHoldDelayIndex,
        _ => null,
    };

    /// <summary>
    /// How long the next round takes at the Steam DOSBox reference speed (<c>cycles=500</c>, 2 µs per instruction; see <see cref="BootTiming"/>), or null when the round is
    /// only a keyboard poll with no wait loop (the title and the file screens), which the host may poll at its own rate.
    /// </summary>
    public double? RoundMicroseconds => Phase switch
    {
        BootPhase.IntroOrigin or BootPhase.IntroPartTwo or BootPhase.IntroPicture or BootPhase.Demo => BootTiming.WaitRoundMicroseconds(Speed),
        BootPhase.IntroHold => BootTiming.HoldRoundMicroseconds(Speed),
        _ => null,
    };

    /// <summary>
    /// Runs one round. <paramref name="key"/> is the key <c>get_key</c> returned for it, or null when no key is ready; lower-case letters are upper-cased here (<c>4fd3-4fdb</c>).
    /// A key a phase does not accept is dropped, as <c>get_key</c> already consumed it.
    /// </summary>
    public void Step(byte? key)
    {
        byte? normal = key is >= LowerA and <= LowerZ ? (byte)(key.Value & UpperCaseMask) : key;
        switch (Phase)
        {
            case BootPhase.IntroOrigin:
                Wait(normal, () => Phase = BootPhase.IntroOriginPoll);
                break;
            case BootPhase.IntroOriginPoll:
                PollOrContinue(normal, ShowIntroPartTwo);
                break;
            case BootPhase.IntroPartTwo:
                Wait(normal, () => Phase = BootPhase.IntroPartTwoPoll);
                break;
            case BootPhase.IntroPartTwoPoll:
                PollOrContinue(normal, ShowIntroPicture);
                break;
            case BootPhase.IntroPicture:
                Wait(normal, BeginHold);
                break;
            case BootPhase.IntroHold:
                Hold();
                break;
            case BootPhase.Title:
                StepTitle(normal);
                break;
            case BootPhase.Demo:
                Wait(normal, NextScene);
                break;
            case BootPhase.NoCharacter:
            case BootPhase.WrongDisk:
            case BootPhase.NotABlank:
                if (normal is not null)
                {
                    ShowTitle();
                }

                break;
            case BootPhase.CharacterGeneration:
                StepCreation(normal);
                break;
            case BootPhase.Playing:
            default:
                break;
        }
    }

    private void Start()
    {
        Speed.Reset();
        Speed.Rebuild();
        DemoFlag = false;
        ShowIntroOrigin();
    }

    private void Wait(byte? key, Action done)
    {
        if (key == Escape)
        {
            ShowTitle();
            return;
        }

        _rounds--;
        if (_rounds == 0)
        {
            done();
        }
    }

    private void PollOrContinue(byte? key, Action next)
    {
        if (key == Escape)
        {
            ShowTitle();
        }
        else
        {
            next();
        }
    }

    private void SetMode(DisplayMode mode)
    {
        Mode = mode;
        Picture = null;
        Screen.Reset();
    }

    private void Draw(IReadOnlyList<TextLine> lines)
    {
        foreach (var line in lines)
        {
            Screen.SetCursor(line.Column, line.Row);
            Screen.Print(line.Text);
        }
    }

    private void ShowIntroOrigin()
    {
        SetMode(DisplayMode.Text);
        Draw(BootScript.IntroOrigin);
        _rounds = BootScript.IntroWaitRounds;
        Phase = BootPhase.IntroOrigin;
    }

    private void ShowIntroPartTwo()
    {
        SetMode(DisplayMode.Text);
        Draw(BootScript.IntroPartTwo);
        _rounds = BootScript.IntroWaitRounds;
        Phase = BootPhase.IntroPartTwo;
    }

    private void ShowIntroPicture()
    {
        SetMode(DisplayMode.Cga);
        Picture = BootScript.IntroPicture;
        _rounds = BootScript.IntroWaitRounds;
        Phase = BootPhase.IntroPicture;
    }

    private void BeginHold()
    {
        _rounds = BootScript.IntroHoldRounds;
        Phase = BootPhase.IntroHold;
    }

    private void Hold()
    {
        _rounds--;
        if (_rounds > 0)
        {
            return;
        }

        if (DemoFlag)
        {
            StartDemo();
        }
        else
        {
            ShowTitle();
        }
    }

    private void ShowTitle()
    {
        SetMode(DisplayMode.Text);
        if (_version is not null)
        {
            Draw([BootScript.VersionFooter(_version)]);
        }

        Draw(BootScript.Title);
        Phase = BootPhase.Title;
    }

    private void StepTitle(byte? key)
    {
        if (key is null)
        {
            return;
        }

        Screen.PutChar(key.Value);
        switch (key.Value)
        {
            case KeyDemo:
                StartDemo();
                break;
            case KeyPlay:
                LoadPlayer();
                break;
            case KeyCreate:
                StartCreate();
                break;
            default:
                ShowTitle();
                break;
        }
    }

    private void StartDemo()
    {
        SetMode(DisplayMode.Cga);
        DemoFlag = true;
        _scene = 0;
        ShowScene();
    }

    private void ShowScene()
    {
        var scene = BootScript.DemoScenes[_scene];
        Picture = scene.Picture;
        Draw([scene.Top, scene.Bottom]);
        _rounds = BootScript.DemoWaitRounds;
        Phase = BootPhase.Demo;
    }

    private void NextScene()
    {
        _scene++;
        if (_scene >= BootScript.DemoScenes.Count)
        {
            ShowIntroOrigin();
            return;
        }

        // 042c-042f: the caption rows and then the whole CGA screen are cleared before the next picture is read.
        Screen.Reset();
        ShowScene();
    }

    private void LoadPlayer()
    {
        SetMode(DisplayMode.Text);
        Screen.SetCursor(BootScript.NoCharacter.Column, BootScript.NoCharacter.Row);
        var record = ReadPlayer();
        if (record is null)
        {
            return;
        }

        if (!record.HasCharacter)
        {
            SetMode(DisplayMode.Text);
            Draw([BootScript.NoCharacter]);
            Phase = BootPhase.NoCharacter;
            return;
        }

        if (Speed.Value == 0)
        {
            Speed.Reset();
        }

        Speed.Rebuild();
        LoadedRecord = record;
        Phase = BootPhase.Playing;
    }

    private void StartCreate()
    {
        SetMode(DisplayMode.Text);
        Screen.SetCursor(BootScript.CreateReadColumn, BootScript.CreateReadRow);
        var record = ReadPlayer();
        if (record is null)
        {
            return;
        }

        if (record.HasCharacter)
        {
            // 5456-5495: the original prints this and then hangs at 5a64. The port always returns to the title on a key and never writes the file (U2-01).
            SetMode(DisplayMode.Text);
            Draw([BootScript.NotABlank, BootScript.PlayerDisk]);
            Phase = BootPhase.NotABlank;
            return;
        }

        Creation = new CharacterGeneration(record, Speed, Screen, Bugs);
        Phase = BootPhase.CharacterGeneration;
    }

    // 52ca-5341: the read. When the file cannot be opened the original prints WRONG DISK and waits for ESC to try again; the port returns to the title on a key (U2-01).
    private PlayerRecord? ReadPlayer()
    {
        var record = _playerFile.Read();
        if (record is null)
        {
            Screen.Print(BootScript.WrongDisk);
            Phase = BootPhase.WrongDisk;
            return null;
        }

        var bytes = record.ToBytes();
        Speed.Value = (ushort)(bytes[SpeedOffset] | (bytes[SpeedOffset + 1] << 8));
        return record;
    }

    private void StepCreation(byte? key)
    {
        if (key is null || Creation is null)
        {
            return;
        }

        Creation.Step(key.Value);
        if (Creation.Saved is null)
        {
            return;
        }

        // 59f6-5a61: PLAYER is written, then text_mode, a cursor at (11, 11) and CALL 0100: the game starts over at the intro.
        _playerFile.Write(Creation.Saved);
        Creation = null;
        Screen.Reset();
        Screen.SetCursor(RestartColumn, RestartRow);
        Start();
    }
}
