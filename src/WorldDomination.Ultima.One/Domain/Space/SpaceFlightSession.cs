using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Runs SPACE flight and front view over an in-memory OUT transfer.</summary>
public sealed partial class SpaceFlightSession
{
    /// <summary>BIOS timer callbacks between flight-view input polls (SPACE 3c29).</summary>
    public const int TimerTicksPerPoll = 2;
    /// <summary>Length of the indexed 320 × 200 flight frame.</summary>
    public const int PixelCount = SpaceFlightScene.Width * SpaceFlightScene.Height;
    private const int PassPolls = 1500;
    private readonly SpaceSession _session;
    private readonly SpaceFlightScene _scene;

    // Lets tests plot a marker pixel to prove the warp never clears the viewport.
    internal SpaceFlightScene Scene => _scene;
    private readonly SpaceAssets _assets;
    private readonly SpaceSectorGrid _grid;
    private readonly SpaceCombatRandom _random;
    private readonly TimeProvider _clock;
    private SpaceHeading _drawnHeading;
    private bool _drawnExhaust, _waitingForTimer;
    private int _emptyPolls;
    private byte _sampledKey;

    private SpaceFlightSession(SpaceSession session, SpaceAssets assets, TimeProvider clock)
    {
        _session = session;
        _assets = assets;
        _scene = new(assets);
        _clock = clock;
        _grid = new(session.RecordSeed);
        _session.Sector = _grid[SpaceSectorGrid.Home];
        _random = new(SpaceCombatRandom.Seed(unchecked((ushort)session.RecordSeed), clock.GetLocalNow()));
        _front = new(_scene, _random, session.Play);
        _front.InitializeStars();
        SaveActiveShip();
        Redraw();
    }

    /// <summary>
    /// Starts flight. When the startup shield check already requires an OUT return, the session is still built
    /// (3bd8-3bf6 draw the cockpit, then 0f25 prints HP and food before the exec), so the host can paint that frame;
    /// <paramref name="returned" /> is then set.
    /// </summary>
    public static SpaceFlightSession Start(
        OutSpaceDeparture departure,
        Func<SpaceAssets> loadAssets,
        out OutTransfer? returned,
        TimeProvider? clock = null,
        SpaceLiftOff? liftOff = null)
    {
        ArgumentNullException.ThrowIfNull(loadAssets);
        var session = new SpaceSession(loadAssets, departure, liftOff?.Log ?? new());
        returned = session.PendingReturn;
        return new(session, session.Assets, clock ?? TimeProvider.System);
    }

    /// <summary>Gets the active ship's remaining fuel.</summary>
    public short Fuel => _session.Fuel;

    /// <summary>Gets the active ship's remaining shields.</summary>
    public short Shields => _session.Shields;

    /// <summary>Gets the typed OUT return, if the visit has ended.</summary>
    public OutTransfer? PendingReturn => _session.PendingReturn;

    /// <summary>Gets the current flight or docking message.</summary>
    public string Message => _session.Log.Last;

    /// <summary>Gets the four text rows (screen rows 21-24), oldest first (5b4c).</summary>
    public IReadOnlyList<string> MessageLines => _session.Log.Lines;

    /// <summary>Gets HP and food as shown on the fatal path just before OUT is launched, or null. They replace the Shld and Fuel readouts in <see cref="StatusCells"/>.</summary>
    public SpaceFatalReadout? FatalReadout => _session.FatalReadout;

    /// <summary>
    /// Gets the BIOS timer callbacks the host waits after the sampled poll. Docking waits (62af) use
    /// three per empty poll and one after a key; flight uses <see cref="TimerTicksPerPoll"/>.
    /// </summary>
    public int PollTicks => _selectingShip || _awaitingDockAck ? (_sampledKey == 0 ? 3 : 1) : TimerTicksPerPoll;

    /// <summary>Copies the visible indexed flight frame.</summary>
    public void CopyPixels(Span<byte> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixels.Length, PixelCount);
        _scene.CopyPixels(pixels);
    }

    // 5b4c: print the text and end the line.
    private void Line(string text) => _session.Log.PrintLine(text);

    // SPACE 386b then 6a3f: advance first, and only then sample the keyboard.
    /// <summary>Advances map-view flight and samples one DOS key before the two-tick wait.</summary>
    public bool BeginPoll(Func<byte> readKey)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        if (IsFrontView || ShowingScan || ShowingStats || _waitingForTimer || PendingReturn is not null)
        {
            return false;
        }

        _session.CheckShields();
        bool changed = PendingReturn is null && !_selectingShip && !_awaitingDockAck && AdvanceFlight();
        if (PendingReturn is null)
        {
            _sampledKey = ReadKey(readKey, prompt: true);
            _waitingForTimer = true;
        }

        return changed;
    }

    // SPACE 3c32–3c68: dispatch only after the wait; a zero byte is not a command.
    /// <summary>Dispatches the sampled key after the host's BIOS timer wait.</summary>
    public bool FinishPoll()
    {
        if (!_waitingForTimer || PendingReturn is not null)
        {
            return false;
        }

        _waitingForTimer = false;
        if (_selectingShip || _awaitingDockAck)
        {
            return HandleStationKey(_sampledKey);
        }

        return DispatchKey(_sampledKey);
    }

    private bool DispatchKey(byte key)
    {
        if (key == 0 && ++_emptyPolls < PassPolls)
        {
            return false;
        }

        _emptyPolls = 0;
        key = key == 0 ? (byte)' ' : key;
        if (IsFrontView)
        {
            DispatchFrontKey(key);
        }
        else
        {
            DispatchFlightKey(key);
        }

        return true;
    }

    private void DispatchFlightKey(byte key)
    {
        SpaceCommand command = SpaceKeyboard.Decode(key, frontView: false);
        if (command == SpaceCommand.Fire)
        {
            // 163c: the flight view has nothing to fire at.
            Refuse(SpaceTexts.FireRefusal);
            return;
        }

        switch (command)
        {
            case SpaceCommand.Pass:
                Line(SpaceTexts.Pass);
                break;
            case SpaceCommand.Hyperjump:
                Hyperjump();
                break;
            case SpaceCommand.ToggleView:
                ToggleView();
                break;
            case SpaceCommand.Scan:
                StartScan();
                break;
            case SpaceCommand.Stats:
                StartStats();
                break;
            case SpaceCommand.ToggleSound:
                ToggleSound();
                break;
            case SpaceCommand.Left or SpaceCommand.Right or SpaceCommand.Up or SpaceCommand.Down:
                Steer(key, command);
                break;
            default:
                Reject(key, command);
                break;
        }
    }

    // 3983: "Noise " then on or off, ending the line.
    private void ToggleSound()
    {
        _session.Log.Print(SpaceTexts.Noise);
        Line(_session.ToggleSound() ? SpaceTexts.NoiseOn : SpaceTexts.NoiseOff);
    }

    // 19bd: print the refusal, then the error beep (sound 1).
    private void Refuse(string text)
    {
        Line(text);
        _session.Play(SpaceSounds.Error);
    }

    /// <summary>Returns and clears the SPACE sound ids requested since the last call (the sound flag is already applied).</summary>
    public IReadOnlyList<int> TakeSounds() => _session.TakeSounds();

    // 3cf4–3d92: A B C D E G K O Q R S T U X have their own refusals; any other byte, F1-F10 and Escape (0f0e) say "Huh?".
    private void Reject(byte key, SpaceCommand command) =>
        Refuse(command == SpaceCommand.InvalidInSpace
            ? SpaceTexts.Refusal(char.ToUpperInvariant((char)key))
            : SpaceTexts.Huh);

    private void Steer(byte key, SpaceCommand command)
    {
        var flight = _session.Flight;
        bool atBerth = AtBerth(flight);
        if (_session.SteerFlight(key, atBerth) && command != SpaceCommand.Up)
        {
            EraseExhaust();
        }
    }

    private bool AdvanceFlight()
    {
        var flight = _session.Flight;
        bool move = flight.IsMoving || _drawnHeading != flight.Heading;
        if (!move && flight.ExhaustPolls == 0)
        {
            return false;
        }

        if (move)
        {
            _scene.DrawShip(_session.ShipType, _drawnHeading, flight.X, flight.Y);
        }

        EraseExhaust();
        flight.Advance();
        if (move)
        {
            _drawnHeading = flight.Heading;
            if (_scene.DrawShip(_session.ShipType, _drawnHeading, flight.X, flight.Y))
            {
                _session.ResolveCollision(_sectorPosition);
            }
            else if (AtBerth(flight))
            {
                ArriveAtStation();
            }
        }

        if (PendingReturn is null && flight.ExhaustPolls != 0)
        {
            _scene.ToggleExhaust(_session.ShipType, _drawnHeading, flight.X, flight.Y);
            _drawnExhaust = true;
        }

        return true;
    }

    private void EraseExhaust()
    {
        if (_drawnExhaust)
        {
            _scene.ToggleExhaust(_session.ShipType, _drawnHeading, _session.Flight.X, _session.Flight.Y);
            _drawnExhaust = false;
        }
    }

    private void Redraw()
    {
        _drawnExhaust = false;
        _scene.DrawScenery(_session.Sector, _sectorPosition == SpaceSectorGrid.Home);
        DrawStationShips();
        var flight = _session.Flight;
        _drawnHeading = flight.Heading;
        _scene.DrawShip(_session.ShipType, _drawnHeading, flight.X, flight.Y);
    }
}
