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

    // 2003: "HyperJump" is printed inline, then the refusal lines or the dots while the ramp runs.
    private void Hyperjump()
    {
        _session.Log.Print(Text(SpaceTexts.HyperJump));
        if (!IsFrontView)
        {
            Line(SpaceTexts.EmptyRefusal);
            Line(SpaceTexts.HyperJumpFront);
            Line(SpaceTexts.HyperJumpFrontNext);
            return;
        }

        if (Fuel < SpaceSession.JumpCost)
        {
            Line(SpaceTexts.EndLine);
            Line(SpaceTexts.NotEnoughFuel);
            return;
        }

        _session.Log.Print(Text(SpaceTexts.HyperJumpDots));

        // 2003: temporarily ramp the cockpit speed, stop aim drift, and suspend command input.
        _jumpSpeed = _session.Speed;
        _jumpPollsPerSpeed = _jumpSpeed < 4 ? 11 : 16;
        _jumpPolls = _jumpPollsPerSpeed;
        _warpSeed = (ushort)(SpaceCombatRandom.ClockWord(_clock.GetLocalNow()) | 0xbbbb);
        _front.StartJump();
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
        // The arrival call to 254b leaves the fighter unset while DS:c9c is set.
        _front.ResetFighter();

        // 2192-2215: "Lightspeed!" after the dots, then the cursor returns to column 10 and the padded completion
        // text overwrites both, ending the line.
        _session.Log.Print(Text(SpaceTexts.Lightspeed));
        _session.Log.SetColumn(10);
        Line(SpaceTexts.HyperJumpDone);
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

    // 14e5: "Inform and Search" is printed inline; the line ends when a key closes the scan.
    private void StartScan()
    {
        _session.Log.Print(Text(SpaceTexts.Scan));
        ShowingScan = true;
        _scanMarkerVisible = true;
        _scene.DrawScan(_grid);
    }

    /// <summary>Gets the sector scan title and where it is drawn (14e5: text column 5, row 4).</summary>
    public (int Column, int Row, string Text) ScanTitle => (5, 4, Text(SpaceTexts.ScanTitle));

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
            Line(SpaceTexts.EndLine);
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
