namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed class SpaceFrontView(
    SpaceFlightScene scene,
    SpaceCombatRandom random,
    Action<int>? play = null)
{
    private const int CenterX = 159, CenterY = 79, AimStep = 4, StarCount = 40, Offscreen = 5000;
    private const int LastFrame = 6, FramePolls = 16, FrameRollMinimum = 20;
    private readonly (int X, int Y)[] _stars = new (int X, int Y)[StarCount];
    private readonly (int X, int Y)[] _oldStars = new (int X, int Y)[StarCount];
    private (int X, int Y) _aim = (CenterX, CenterY), _aimVelocity, _fighter;
    private (int X, int Y) _attackOrigin, _attackEnd;
    private bool _erasePlayerShot, _attackBeam, _enemyHit, _restoreCrosshair;
    private int _frame, _framePolls, _warpStep;
    private ushort _warpSeed;

    internal (int X, int Y) FighterPosition => _fighter;

    internal void InitializeStars()
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i] = NewStar();
            _oldStars[i] = (_aim.X + 3, _aim.Y + 3);
        }
    }

    internal void Redraw()
    {
        scene.DrawFrontFrame();
        InitializeStars();
        scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
    }

    internal void ResetFighter() => _fighter = default;

    internal void Aim(SpaceCommand command) => _aimVelocity = command switch
    {
        SpaceCommand.Left => (-AimStep, 0),
        SpaceCommand.Right => (AimStep, 0),
        SpaceCommand.Up => (0, -AimStep),
        _ => (0, AimStep)
    };

    internal void Pass()
    {
        _aim = (CenterX, CenterY);
        _aimVelocity = default;
        scene.ClearViewport();
        scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
    }

    // SPACE 3330: stars/crosshair first, then retrace wait, then the moving target and attack.
    // 1c2a plays sound 9 first (1c34) and again just before it returns (1dd0).
    internal void AdvanceStars(bool leaveTrails = false, bool warping = false)
    {
        play?.Invoke(SpaceSounds.Star);
        MoveStars(leaveTrails, warping);
        play?.Invoke(SpaceSounds.Star);
    }

    private void MoveStars(bool leaveTrails, bool warping)
    {
        if (_erasePlayerShot)
        {
            PaintPlayerShot(visible: false);
            scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
            _erasePlayerShot = false;
        }

        bool aiming = _aimVelocity != default;
        if (aiming || warping)
        {
            // 1c5e: both warp passes erase the crosshair first; only the cruise path (mode 2) redraws it.
            scene.DrawCrosshair(_aim.X, _aim.Y, visible: false);
        }

        for (int i = 0; i < _stars.Length; i++)
        {
            var (oldX, oldY) = _oldStars[i];
            if (!leaveTrails && InViewport(oldX, oldY))
            {
                scene.DrawStar(oldX, oldY, visible: false);
            }

            var (x, y) = _stars[i];
            x += Expand(x, 8);
            y += Expand(y, 6);
            bool visible = InViewport(x + _aim.X, y + _aim.Y);
            _stars[i] = visible ? (x, y) : NewStar();
            _oldStars[i] = (_stars[i].X + _aim.X, _stars[i].Y + _aim.Y);
            if (visible)
            {
                scene.DrawStar(x + _aim.X, y + _aim.Y, visible: true);
            }
        }

        if (aiming)
        {
            AdvanceAim();
            scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
        }
    }

    private void AdvanceAim()
    {
        if (_aim.X + _aimVelocity.X is > 20 and < 300)
        {
            _aim.X += _aimVelocity.X;
        }
        else
        {
            _aimVelocity.X = 0;
        }

        if (_aim.Y + _aimVelocity.Y is > 20 and < 140)
        {
            _aim.Y += _aimVelocity.Y;
        }
        else
        {
            _aimVelocity.Y = 0;
        }
    }

    // 1b21: random quadrant, then per-axis distances away from the crosshair.
    private (int X, int Y) NewStar()
    {
        int quadrant = random.Next(0, 255) / 64;
        int x = random.Next(2, 255) / 2, y = random.Next(4, 255) / 4;
        x = quadrant is 1 or 2 ? -x : x;
        y = quadrant >= 2 ? -y : y;
        return InViewport(x + _aim.X, y + _aim.Y) ? (x, y) : (Offscreen, Offscreen);
    }

    private static int Expand(int value, int divisor)
    {
        int step = value / divisor;
        return step == 0 ? Math.Sign(value) : step;
    }

    private static bool InViewport(int x, int y) => x is > 20 and < 300 && y is > 20 and < 140;

    // 3330: the enemy moves away from the aim; frame growth and position jointly determine targeting.
    internal bool AdvanceFighter(int speed, bool jumping = false)
    {
        var (oldX, oldY) = _fighter;
        int dx = _aim.X - oldX, dy = _aim.Y - oldY;
        PaintFighter(visible: false);
        _fighter = (oldX - Math.Sign(dx), oldY - Math.Sign(dy));
        if (_fighter.X is < 30 or > 280 || _fighter.Y is < 24 or > 125)
        {
            RespawnFighter(jumping);
        }
        else if (_framePolls < (jumping ? 8 - speed : FramePolls))
        {
            _framePolls++;
        }
        else
        {
            if ((random.Next(1, (speed + 3) * 10) > FrameRollMinimum || jumping) && ++_frame > LastFrame)
            {
                RespawnFighter(jumping);
            }

            _framePolls = 0;
        }

        PaintFighter(visible: true);
        _restoreCrosshair = Math.Abs(dx) <= 3 || Math.Abs(dy) <= 3;
        if (_fighter.X != 0 && random.Next(1, 200) < 4 && _frame != 0 && !jumping)
        {
            BeginAttack();
            return true;
        }

        RestoreCrosshair();
        return false;
    }

    internal void SpawnFighter(int frame = 0)
    {
        // 254b: 5fff clamps the upper bound to 255, even though the caller passes 280.
        _fighter = (random.Next(40, 255), random.Next(40, 120));
        _frame = frame;
    }

    internal void StartJump()
    {
        _aimVelocity = default;
        _framePolls = 20;
    }

    // 20cc-2106: erase the 40 saved star pixels (there is no viewport clear), reseed and start pass 1.
    internal void BeginWarp(ushort seed)
    {
        foreach (var (x, y) in _oldStars)
        {
            if (InViewport(x, y))
            {
                scene.DrawStar(x, y, visible: false);
            }
        }

        _warpSeed = seed;
        _warpStep = 0;
        random.Reseed(seed);
        InitializeStars();
    }

    /// <summary>Gets the DOSBox time the next warp step takes.</summary>
    internal TimeSpan WarpStepDuration => _warpStep < SpaceWarp.TrailSteps ? SpaceWarp.TrailStep : SpaceWarp.EraseStep;

    // 213f and 2164: 201 steps without erasing, then a reseeded replay of 200 steps that erases. Returns true when done.
    internal bool StepWarp()
    {
        AdvanceStars(leaveTrails: _warpStep < SpaceWarp.TrailSteps, warping: true);
        _warpStep++;
        if (_warpStep == SpaceWarp.TrailSteps)
        {
            random.Reseed(_warpSeed);
            InitializeStars();
        }

        return _warpStep == SpaceWarp.TrailSteps + SpaceWarp.EraseSteps;
    }

    internal void RestoreJumpCrosshair() => scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);

    private void RespawnFighter(bool jumping)
    {
        if (jumping)
        {
            ResetFighter();
        }
        else
        {
            SpawnFighter();
        }
    }

    // 31d7: of the four firing quadrants, only the first damages the active ship.
    private void BeginAttack()
    {
        int roll = random.Next(1, 255);
        var box = SpaceData.FighterHitBox(_frame);
        _attackOrigin = (_fighter.X + box.Right / 2, _fighter.Y + box.Bottom);
        _attackEnd = roll switch
        {
            < 64 => (159, 135),
            < 128 => (159, 20),
            <= 192 => (290, 79),
            _ => (20, 79)
        };
        _enemyHit = roll < 64;
        _attackBeam = true;
        scene.DrawBeam(_attackOrigin, _attackEnd, visible: true);
        play?.Invoke(SpaceSounds.Beam); // 32a2.
    }

    internal bool FinishAttack()
    {
        if (!_attackBeam)
        {
            return false;
        }

        scene.DrawBeam(_attackOrigin, _attackEnd, visible: false);
        RestoreCrosshair();
        _attackBeam = false;
        return _enemyHit;
    }

    private void RestoreCrosshair()
    {
        if (_restoreCrosshair)
        {
            scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
        }
    }

    internal SpaceShot Fire(SpaceSession session)
    {
        if (session.Fuel < SpaceSession.ShotCost)
        {
            return SpaceShot.Blocked;
        }

        PaintFighter(visible: true);
        PaintPlayerShot(visible: true);
        session.Play(SpaceSounds.Beam); // 22ed.
        PaintFighter(visible: false);
        var shot = session.Fire(
            (short)(_aim.X - _fighter.X),
            (short)(_aim.Y - _fighter.Y),
            _fighter.X == 0 ? null : SpaceData.FighterHitBox(_frame));
        if (shot == SpaceShot.Hit)
        {
            RemoveHitFighter(session.Enemies);
        }

        _erasePlayerShot = shot != SpaceShot.Ace;
        return shot;
    }

    internal void FinishAce(int enemies)
    {
        Redraw();
        RemoveHitFighter(enemies);
        PaintPlayerShot(visible: false);
        scene.DrawCrosshair(_aim.X, _aim.Y, visible: true);
    }

    private void RemoveHitFighter(int enemies)
    {
        if (enemies == 0)
        {
            ResetFighter();
        }
        else
        {
            SpawnFighter();
        }
    }

    private void PaintPlayerShot(bool visible)
    {
        scene.DrawBeam((20, 140), _aim, visible);
        scene.DrawBeam((300, 140), _aim, visible);
    }

    private void PaintFighter(bool visible)
    {
        if (_fighter.X != 0)
        {
            scene.DrawFighter(_fighter.X, _fighter.Y, _frame, visible);
        }
    }
}
