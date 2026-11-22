namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private const int MaximumJumpSpeed = 8;
    private (int X, int Y) _sectorPosition = SpaceSectorGrid.Home;
    private int _jumpSpeed, _jumpPolls, _jumpPollsPerSpeed;
    private ushort _warpSeed;
    private bool _jumpDecelerating, _scanMarkerVisible;

    /// <summary>Gets the current zero-based grid coordinates.</summary>
    public (int X, int Y) SectorPosition => _sectorPosition;

    /// <summary>Gets whether the modal sector scan is visible.</summary>
    public bool ShowingScan { get; private set; }

    /// <summary>BIOS callbacks between scan marker changes (SPACE 14e5).</summary>
    public const int ScanBlinkTicks = 7;

    internal SpaceSectorGrid Grid => _grid;

    private string StartJump()
    {
        if (Fuel < SpaceSession.JumpCost)
        {
            return "Not enough fuel.";
        }

        // 2003: temporarily ramp the cockpit speed, stop aim drift, and suspend command input.
        _jumpSpeed = _session.Speed;
        _jumpPollsPerSpeed = _jumpSpeed < 4 ? 11 : 16;
        _jumpPolls = _jumpPollsPerSpeed;
        _warpSeed = (ushort)(SpaceCombatRandom.ClockWord(_clock.GetLocalNow()) | 0xbbbb);
        _front.StartJump();
        return "Hyperjump";
    }

    private void FinishJumpPoll(Action clearKeys)
    {
        if (--_jumpPolls != 0)
        {
            return;
        }

        _jumpPolls = _jumpPollsPerSpeed;
        if (!_jumpDecelerating && _jumpSpeed < MaximumJumpSpeed)
        {
            _jumpSpeed++;
            return;
        }

        if (!_jumpDecelerating)
        {
            // The two warp passes have no retrace wait in DOS; batch them before deceleration.
            _front.DrawWarp(_warpSeed);
            _jumpDecelerating = true;
        }
        else
        {
            _jumpSpeed--;
        }

        if (_jumpSpeed == _session.Speed)
        {
            CompleteJump(clearKeys);
        }
    }

    private void CompleteJump(Action clearKeys)
    {
        _session.SpendJumpFuel();
        _random.Reseed((ushort)(SpaceCombatRandom.ClockWord(_clock.GetLocalNow()) + 0x4d2));
        clearKeys();
        _jumpSpeed = 0;
        _jumpDecelerating = false;
        _front.RestoreJumpCrosshair();
        TransferActiveShip();
        // 21ec calls 1e1c with spawning still suppressed by DS:c9c. Initialize after
        // lifting suppression here, rather than inside the first ordinary cockpit poll.
        EnterEncounter(_session.Sector.Enemies);
        Message = "Hyperjump complete.";
    }

    private void TransferActiveShip()
    {
        // 1e1c: transfer the active slot only. Velocity and heading survive; local position resets.
        var (dx, dy) = _session.Flight.JumpDirection;
        Ships[_activeShip] = null;
        _sectorPosition = (WrapSector(_sectorPosition.X + dx), WrapSector(_sectorPosition.Y + dy));
        _session.Sector = _grid[_sectorPosition];
        _activeShip = Array.IndexOf(Ships, null);
        _session.Flight.ArriveFromJump();
        SaveActiveShip();
    }

    private static int WrapSector(int index) => (index + SpaceSectorGrid.Size) % SpaceSectorGrid.Size;

    private string StartScan()
    {
        ShowingScan = true;
        _scanMarkerVisible = true;
        _scene.DrawScan(_grid);
        return "Sector Scan";
    }

    /// <summary>Consumes a scan acknowledgement or blinks the current sector without advancing flight.</summary>
    public bool PollScan(Func<byte> readKey, bool blinkElapsed)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        if (!ShowingScan)
        {
            return false;
        }

        if (readKey() != 0)
        {
            ShowingScan = false;
            Message = string.Empty;
            if (IsFrontView)
            {
                _front.Redraw();
            }
            else
            {
                Redraw();
            }

            return true;
        }

        if (blinkElapsed)
        {
            _scanMarkerVisible = !_scanMarkerVisible;
            _scene.DrawScanCell(_grid, _sectorPosition, _scanMarkerVisible);
        }

        return blinkElapsed;
    }
}
