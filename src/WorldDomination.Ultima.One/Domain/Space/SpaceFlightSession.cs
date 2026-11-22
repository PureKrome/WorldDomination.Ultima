using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Runs the DOS center-sector flight scene over an in-memory SPACE transfer.</summary>
public sealed partial class SpaceFlightSession
{
    /// <summary>BIOS timer callbacks between flight-view input polls (SPACE 3c29).</summary>
    public const int TimerTicksPerPoll = 2;
    /// <summary>Length of the indexed 320 × 200 flight frame.</summary>
    public const int PixelCount = SpaceFlightScene.Width * SpaceFlightScene.Height;
    private const int PassPolls = 1500;
    private readonly SpaceSession _session;
    private readonly SpaceFlightScene _scene;
    private readonly SpaceAssets _assets;
    private SpaceHeading _drawnHeading;
    private bool _drawnExhaust, _waitingForTimer;
    private int _emptyPolls;
    private byte _sampledKey;

    private SpaceFlightSession(SpaceSession session, SpaceAssets assets)
    {
        _session = session;
        _assets = assets;
        _scene = new(assets);
        InitializeStation();
        Redraw();
    }

    /// <summary>Starts flight unless the startup shield check already requires an OUT return.</summary>
    public static SpaceFlightSession? Start(
        OutSpaceDeparture departure,
        Func<SpaceAssets> loadAssets,
        out OutTransfer? returned)
    {
        ArgumentNullException.ThrowIfNull(loadAssets);
        var session = new SpaceSession(departure);
        returned = session.PendingReturn;
        return returned is null ? new(session, loadAssets()) : null;
    }

    /// <summary>Gets the active ship's remaining fuel.</summary>
    public short Fuel => _session.Fuel;

    /// <summary>Gets the active ship's remaining shields.</summary>
    public short Shields => _session.Shields;

    /// <summary>Gets the typed OUT return, if the visit has ended.</summary>
    public OutTransfer? PendingReturn => _session.PendingReturn;

    /// <summary>Gets the current flight or docking message.</summary>
    public string Message { get; private set; } = string.Empty;

    /// <summary>Copies the visible indexed flight frame.</summary>
    public void CopyPixels(Span<byte> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixels.Length, PixelCount);
        _scene.CopyPixels(pixels);
    }

    // SPACE 386b then 6a3f: advance first, and only then sample the keyboard.
    /// <summary>Advances the scene and samples one DOS key before the two-tick wait.</summary>
    public bool BeginPoll(Func<byte> readKey)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        if (_waitingForTimer || PendingReturn is not null)
        {
            return false;
        }

        _session.CheckShields();
        bool changed = PendingReturn is null && !_selectingShip && !_awaitingDockAck && AdvanceFlight();
        if (PendingReturn is null)
        {
            _sampledKey = readKey();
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

        if (_sampledKey == 0 && ++_emptyPolls < PassPolls)
        {
            return false;
        }

        _emptyPolls = 0;
        DispatchFlightKey(_sampledKey == 0 ? (byte)' ' : _sampledKey);
        return true;
    }

    private void DispatchFlightKey(byte key)
    {
        SpaceCommand command = SpaceKeyboard.Decode(key, frontView: false);
        Message = command switch
        {
            SpaceCommand.Pass => "Pass",
            SpaceCommand.Fire or SpaceCommand.Hyperjump => "Front view required.",
            SpaceCommand.ToggleView or SpaceCommand.Scan or SpaceCommand.Stats => "Not ported yet.",
            SpaceCommand.ToggleSound => _session.ToggleSound() ? "Sound on" : "Sound off",
            SpaceCommand.Left or SpaceCommand.Right or SpaceCommand.Up or SpaceCommand.Down => Steer(key, command),
            _ => "Invalid command."
        };
    }

    private string Steer(byte key, SpaceCommand command)
    {
        var flight = _session.Flight;
        bool atBerth = AtBerth(flight);
        if (!_session.SteerFlight(key, atBerth))
        {
            return Fuel == 0 ? "Out of fuel." : "Collision!";
        }

        if (command != SpaceCommand.Up)
        {
            EraseExhaust();
        }

        return string.Empty;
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
                Message = "Collision!";
                _session.ResolveCenterCollision();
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
        _scene.DrawScenery();
        DrawStationShips();
        var flight = _session.Flight;
        _drawnHeading = flight.Heading;
        _scene.DrawShip(_session.ShipType, _drawnHeading, flight.X, flight.Y);
    }
}
