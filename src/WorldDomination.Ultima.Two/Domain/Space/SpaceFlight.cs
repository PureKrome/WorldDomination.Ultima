using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The flight screen and its command loop (<c>6999-7289</c>, entered from the rocket launch, <c>395e</c>): start with the destination's coordinates, fly, hyperwarp to
/// typed coordinates and request a landing. <see cref="Begin"/> runs the start up to the first <c>CMD:</c> prompt, <see cref="Press"/> and <see cref="EnterDigit"/> feed keys,
/// <see cref="Idle"/> is one idle pass of the stars, and <see cref="TakeText"/> returns what the original prints. The drawing (stars, ship, status panel
/// <c>6fa3-7011</c>), the delays, the speaker output and the calibration loops are the host's; the host learns of each star pass through the frame callback. Evidence: docs/ultima2/exe/ULTIMAII-space.md.
/// </summary>
public sealed class SpaceFlight
{
    private const byte ExplodeBelowArmour = 5;
    private const byte OffCourseMask = 3;
    private const byte OffCourseCoordinateMask = 7;
    private const int EngageFirstFrames = 0x80;
    private const int WarpFrames = 0x40;
    private const byte IdleMode = 0x80;
    private const byte WarpDownMode = 3;
    private const byte FirstFastMode = 2;
    private const ushort SweepStart = 0x2200;
    private const ushort BlipCountdown = 0x18;
    private const ushort QuietCountdown = 0xe0;
    private const int BlipBaseDivisor = 0x100;
    private const int BlipPitchMask = 0x1f;
    private const byte LeftVanishX = 0x20;
    private const byte RightVanishX = 0xdf;
    private const byte ClimbVanishY = 0x10;
    private const byte DiveVanishY = 0x6f;
    private const byte CentreVanishX = 0x80;
    private const byte CentreVanishY = 0x40;
    private const byte HomeEra = 4;

    private readonly System.Text.StringBuilder _text = new();
    private readonly List<FlightSpeakerEvent> _speakerEvents = [];
    private int _star;
    private readonly OverworldState _state;
    private readonly IRandomByte _random;
    private readonly Action<SpaceFlight>? _onFrame;
    private byte _mode;
    private ushort _sweep;
    private ushort _sweepStep;
    private ushort _blipCounter;

    private SpaceFlight(OverworldState state, IRandomByte random, Action<SpaceFlight>? onFrame)
    {
        _state = state;
        _random = random;
        _onFrame = onFrame;
    }

    /// <summary>The star field the host draws.</summary>
    public StarField Stars { get; } = new();

    /// <summary>The ship's XENO coordinate (<c>[4ca]</c>).</summary>
    public byte PositionX { get; private set; }

    /// <summary>The ship's YAKO coordinate (<c>[4cb]</c>).</summary>
    public byte PositionY { get; private set; }

    /// <summary>The ship's ZABO coordinate (<c>[4cc]</c>).</summary>
    public byte PositionZ { get; private set; }

    /// <summary>The fuel left (<c>[e5]</c>, packed BCD).</summary>
    public byte Fuel => _state.PlayerBytes[SpaceOffsets.Fuel];

    /// <summary>What the flight waits for.</summary>
    public SpacePrompt Prompt { get; private set; }

    /// <summary>How the flight ended; <see cref="SpaceEnd.None"/> while it goes on.</summary>
    public SpaceEnd End { get; private set; }

    /// <summary>The destination landed on (0-9) when <see cref="End"/> is <see cref="SpaceEnd.Landed"/>.</summary>
    public byte? Landing { get; private set; }

    /// <summary>The pass mode <c>[4c7]</c> of the frame being reported: 0 and 1, then 2 to 0x7e even, and 0x80 while idle.</summary>
    public byte Mode => _mode;

    /// <summary>The loop the frame being reported belongs to; each has its own <c>delay_loop</c> after the pass.</summary>
    public FlightLoop Loop { get; private set; }

    /// <summary>The number of star passes run so far (every frame the host would draw).</summary>
    public int Frames { get; private set; }

    /// <summary>True while the speaker is switched off (<c>cs:[6998]</c> = 0xff); false after a blip turned it on.</summary>
    public bool SpeakerOff { get; private set; }

    /// <summary>The divisor of the last random blip (<c>7258-7268</c>), 0x100-0x2000; the sweep tone of the first two modes is <see cref="SweepDivisor"/>.</summary>
    public int LastBlipDivisor { get; private set; }

    /// <summary>The sweep tone divisor (<c>cs:[6990]</c>), advanced once per star in the first two modes (<c>6c3a-6c4c</c>).</summary>
    public int SweepDivisor => _sweep;

    /// <summary>
    /// Starts the flight (<c>699a-6a86</c>): the ship takes the coordinates of the current destination (<c>[6d]</c>), one unit of fuel is used up, the stars are placed and
    /// the hyperwarp-in runs. The armour must be REFLECT or better (<c>[62] &gt;= 5</c>) or the ship explodes (<c>6a54-6a77</c>).
    /// </summary>
    public static SpaceFlight Begin(OverworldState state, IRandomByte random, Action<SpaceFlight>? onFrame = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        if (state.Destination >= SpaceDestinations.Count)
        {
            // The original would index the three tables past their ends and fly from whatever EXE bytes lie there; that read is refused (docs/ultima2/bugs_and_differences.md).
            throw new ArgumentOutOfRangeException(nameof(state), "The destination number is above 9.");
        }

        var flight = new SpaceFlight(state, random, onFrame) { SpeakerOff = true };
        flight.Stars.VanishX = CentreVanishX;
        flight.Stars.VanishY = CentreVanishY;
        (flight.PositionX, flight.PositionY, flight.PositionZ) = SpaceDestinations.Coordinates(state.Destination);
        byte[] player = state.PlayerBytes;
        player[SpaceOffsets.Fuel] = Bcd.SubtractWithBorrow(player[SpaceOffsets.Fuel], 1, false, out _);
        flight.Stars.Initialize();
        flight.Engage();
        if (flight.End != SpaceEnd.None)
        {
            return flight;
        }

        if (player[SpaceOffsets.Armour] < ExplodeBelowArmour)
        {
            flight.Append(SpaceTexts.Exploded);
            flight.Finish(SpaceEnd.Exploded);
            return flight;
        }

        flight.AskCommand();
        return flight;
    }

    /// <summary>Returns the text printed since the last call.</summary>
    public string TakeText()
    {
        string text = _text.ToString();
        _text.Clear();
        return text;
    }

    /// <summary>One idle pass of the stars while a prompt waits for a key (<c>6a86-6a95</c>, <c>6f7f-6f8e</c>).</summary>
    public void Idle()
    {
        if (Prompt != SpacePrompt.None)
        {
            Loop = FlightLoop.Waiting;
            Frame();
        }
    }

    /// <summary>Gives the command prompt a key (<c>6a97-6ac9</c>); ignored while another prompt waits.</summary>
    public void Press(SpaceKey key)
    {
        if (Prompt != SpacePrompt.Command)
        {
            return;
        }

        switch (key)
        {
            case SpaceKey.West:
                Steer(SpaceTexts.Left, LeftVanishX, CentreVanishY);
                break;
            case SpaceKey.East:
                Steer(SpaceTexts.Right, RightVanishX, CentreVanishY);
                break;
            case SpaceKey.North:
                Steer(SpaceTexts.Climb, CentreVanishX, ClimbVanishY);
                break;
            case SpaceKey.South:
                Steer(SpaceTexts.Dive, CentreVanishX, DiveVanishY);
                break;
            case SpaceKey.Hyperwarp:
                StartHyperwarp();
                break;
            case SpaceKey.Land:
                RequestLanding();
                break;
            default:
                Centre();
                break;
        }
    }

    /// <summary>Gives a coordinate prompt its digit (<c>6f7f-6fa2</c>): keys other than <c>0</c>-<c>9</c> are ignored there, so the host passes only digits 0-9.</summary>
    public void EnterDigit(byte digit)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digit, 9);
        switch (Prompt)
        {
            case SpacePrompt.Xeno:
                PositionX = digit;
                Append((char)('0' + digit));
                Append(SpaceTexts.Yako);
                Prompt = SpacePrompt.Yako;
                break;
            case SpacePrompt.Yako:
                PositionY = digit;
                Append((char)('0' + digit));
                Append(SpaceTexts.Zabo);
                Prompt = SpacePrompt.Zabo;
                break;
            case SpacePrompt.Zabo:
                PositionZ = digit;
                Append((char)('0' + digit));
                Warp();
                break;
            default:
                break;
        }
    }

    private void Append(string text) => _text.Append(text);

    private void Append(char text) => _text.Append(text);

    /// <summary>
    /// The speaker calls made since the last call, in order, each with the number of stars of its pass already moved (<c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>). The host takes them
    /// in the frame callback; what is left after the last pass (the stop at the end) is taken when the passes are shown.
    /// </summary>
    public IReadOnlyList<FlightSpeakerEvent> TakeSpeakerEvents()
    {
        FlightSpeakerEvent[] events = [.. _speakerEvents];
        _speakerEvents.Clear();
        return events;
    }

    private void Frame()
    {
        _star = 0;
        Stars.Step(AfterStar);
        _star = 0;
        Frames++;
        _onFrame?.Invoke(this);
    }

    // 6c33-6c59: the first two modes sweep the tone, the rest count down to the next blip.
    private void AfterStar()
    {
        _star++;
        if (_mode < FirstFastMode)
        {
            _sweep = (ushort)(_sweep + _sweepStep);
            Speaker(FlightSpeakerAction.SetDivisor, _sweep); // 6c4c: speaker_set_divisor, count 1.
        }
        else if (--_blipCounter == 0)
        {
            Blip();
        }
    }

    // 7242-7275.
    private void Blip()
    {
        if (SpeakerOff)
        {
            byte draw = _random.Next();
            LastBlipDivisor = (((draw & BlipPitchMask) << 8) + BlipBaseDivisor);
            SwitchSpeakerOn((ushort)LastBlipDivisor);
            Speaker(FlightSpeakerAction.SetDivisor, (ushort)LastBlipDivisor); // 726b: speaker_set_divisor, count 1.
            _blipCounter = BlipCountdown;
        }
        else
        {
            SwitchSpeakerOff();
            _blipCounter = QuietCountdown;
        }
    }

    // 7276, when it was off: speaker_start with the divisor in BX.
    private void SwitchSpeakerOn(ushort divisor)
    {
        if (SpeakerOff)
        {
            SpeakerOff = false;
            Speaker(FlightSpeakerAction.Start, divisor);
        }
    }

    // 7289, when it was on: speaker_stop.
    private void SwitchSpeakerOff()
    {
        if (!SpeakerOff)
        {
            SpeakerOff = true;
            Speaker(FlightSpeakerAction.Stop, 0);
        }
    }

    private void Speaker(FlightSpeakerAction action, ushort divisor) => _speakerEvents.Add(new FlightSpeakerEvent(action, divisor, _star));

    private void Centre()
    {
        Stars.VanishX = CentreVanishX;
        Stars.VanishY = CentreVanishY;
    }

    private void AskCommand() // 6a79-6a86
    {
        Append(SpaceTexts.CommandPrompt);
        Prompt = SpacePrompt.Command;
    }

    private void Steer(string text, byte vanishX, byte vanishY)
    {
        Append(text);
        Stars.VanishX = vanishX;
        Stars.VanishY = vanishY;
        AskCommand();
    }

    // 6ec5-6f4a
    private void StartHyperwarp()
    {
        byte[] player = _state.PlayerBytes;
        if (player[SpaceOffsets.Fuel] == 0)
        {
            Append(SpaceTexts.NoFuel);
            AskCommand();
            return;
        }

        player[SpaceOffsets.Fuel] = Bcd.SubtractWithBorrow(player[SpaceOffsets.Fuel], 1, false, out _);
        Centre();
        Append(SpaceTexts.HyperwarpTo);
        Prompt = SpacePrompt.Xeno;
    }

    // 6f2f-6f7c: the warp-out animation, then the hyperwarp-in at the typed coordinates.
    private void Warp()
    {
        Append(SpaceTexts.PrepareForHyperwarp);
        Prompt = SpacePrompt.None;
        Stars.ResetGenerator();
        Loop = FlightLoop.Warp;
        do
        {
            Frame();
            _mode--;
        }
        while (_mode != FirstFastMode);

        Stars.ResetGenerator();
        for (int i = 0; i < WarpFrames; i++)
        {
            Frame();
        }

        Engage();
        if (End == SpaceEnd.None)
        {
            AskCommand();
        }
    }

    // 6dfd-6ec4
    private void Engage()
    {
        Append(SpaceTexts.HyperwarpEngaged);
        _mode = 0;
        Loop = FlightLoop.Engage;
        Stars.ResetGenerator();
        _sweep = SweepStart;
        _sweepStep = ushort.MaxValue;
        SwitchSpeakerOn(SweepStart); // 6e30: BX is still 0x2200.
        for (int i = 0; i < EngageFirstFrames; i++)
        {
            Frame();
        }

        _mode = 1;
        Stars.ResetGenerator();
        _sweepStep = 1;
        for (int i = 0; i < EngageFirstFrames; i++)
        {
            Frame();
        }

        _mode++;
        _blipCounter = 1;
        Loop = FlightLoop.Accelerate;
        do
        {
            Frame();
            _mode += 2;
        }
        while (_mode < IdleMode);

        if ((_state.PlayerBytes[SpaceOffsets.Fuel] & OffCourseMask) == OffCourseMask)
        {
            Append(SpaceTexts.ShipOffCourse);
            PositionX = (byte)(Stars.NextGeneratorByte() & OffCourseCoordinateMask);
            PositionY = (byte)(Stars.NextGeneratorByte() & OffCourseCoordinateMask);
            PositionZ = (byte)(Stars.NextGeneratorByte() & OffCourseCoordinateMask);
        }

        Locate();
    }

    // 7030-7184: the sun, a destination or deep space; sets [6d].
    private void Locate()
    {
        if (PositionX == SpaceDestinations.SunCoordinate && PositionY == SpaceDestinations.SunCoordinate && PositionZ == SpaceDestinations.SunCoordinate)
        {
            Append(SpaceTexts.HitTheSun);
            Finish(SpaceEnd.HitTheSun);
            return;
        }

        byte? found = SpaceDestinations.Find(PositionX, PositionY, PositionZ);
        if (found is null)
        {
            Append(SpaceTexts.DeepSpace);
            _state.Destination = SpaceDestinations.DeepSpace;
            return;
        }

        _state.Destination = found.Value;
        Append(SpaceTexts.Orbiting);
        Append(SpaceDestinations.Name(found.Value));
        Append('\r');
    }

    // 7185-7241
    private void RequestLanding()
    {
        Centre();
        Append(SpaceTexts.LandingRequested);
        Locate();
        if (End != SpaceEnd.None)
        {
            return;
        }

        if (_state.Destination == SpaceDestinations.DeepSpace)
        {
            Append(SpaceTexts.RequestDenied);
            AskCommand();
            return;
        }

        // 71e8 and 7222: one more star pass (6b3d, in the mode and blip counter the idle loop left) and its delay_loop(0x14), the one of the idle passes, before the file is chosen.
        Loop = FlightLoop.Waiting;
        Frame();

        if (_state.Destination == 0)
        {
            _state.Family = MapFileFamily.Era;
            _state.Era = HomeEra;
        }
        else
        {
            _state.Family = MapFileFamily.Planet;
            _state.Era = _state.Destination;
        }

        _state.MapNumber = 0;
        Landing = _state.Destination;
        Finish(SpaceEnd.Landed);
    }

    private void Finish(SpaceEnd end)
    {
        End = end;
        Prompt = SpacePrompt.None;
        SwitchSpeakerOff(); // 7289 (7203, 723e, 6a74)
    }
}
