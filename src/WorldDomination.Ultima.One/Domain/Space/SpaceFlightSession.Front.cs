namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private const int AceAcknowledgementPollLimit = 10_001;
    private readonly SpaceFrontView _front;
    private bool _frontPollOpen, _enemyFiring;
    private int _aceAcknowledgementPolls;

    /// <summary>Gets whether the cockpit view, rather than the local flight map, is active.</summary>
    public bool IsFrontView => _session.FrontView;

    /// <summary>Gets the front-view speed setting.</summary>
    public int Speed => _jumpSpeed == 0 ? _session.Speed : _jumpSpeed;

    /// <summary>Gets the persistent experience word.</summary>
    public short Experience => _session.Experience;

    /// <summary>Gets the persistent vessel kill count.</summary>
    public short VesselsDestroyed => _session.Kills;

    /// <summary>Gets the retrace count between the stars and targeting stages of a front poll.</summary>
    public int FrontRetraces => _assets.Retraces(Speed);

    /// <summary>Gets the BIOS callbacks to wait for the current attack or presentation.</summary>
    public int FrontPauseTicks => ShowingAce && !AwaitingAceAcknowledgement ? 5 : _enemyFiring ? 2 : 0;

    /// <summary>Gets whether the exact-twentieth-kill presentation is active.</summary>
    public bool ShowingAce { get; private set; }

    /// <summary>The three lines inside the Ace panel as (text column, text row, text), from 21fc.</summary>
    public static IReadOnlyList<(int Column, int Row, string Text)> AcePanelText { get; } =
    [
        (11, 6, "Thou hast achieved"),
        (14, 8, "the rank of"),
        (15, 10, "Space Ace!")
    ];

    /// <summary>Gets whether the Ace panel has entered its bounded DOS acknowledgement poll.</summary>
    public bool AwaitingAceAcknowledgement => _aceAcknowledgementPolls != 0;

    internal (int X, int Y) FighterPosition => _front.FighterPosition;

    // Starts an encounter with an already spawned fighter for combat fixtures.
    internal void EnterEncounter(int enemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(enemies);
        _session.Enemies = enemies;
        if (enemies != 0)
        {
            _front.SpawnFighter();
        }
        else
        {
            _front.ResetFighter();
        }
    }

    /// <summary>Advances the stars and aim before waiting for the speed-dependent retraces.</summary>
    public void BeginFrontPoll()
    {
        if (!IsFrontView || _frontPollOpen || ShowingAce || ShowingScan || ShowingStats || PendingReturn is not null)
        {
            return;
        }

        _frontPollOpen = true;
        if (!_jumpDecelerating)
        {
            _session.Flight.CountExhaust();
        }

        _front.AdvanceStars();
    }

    /// <summary>Updates the fighter and samples one key, or suspends until the enemy beam has elapsed.</summary>
    public void FinishFrontPoll(Func<byte> readKey, Action clearKeys)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(clearKeys);
        if (!_frontPollOpen || _enemyFiring || PendingReturn is not null)
        {
            return;
        }

        if (!_jumpDecelerating && _session.Enemies != 0 && _front.AdvanceFighter(Speed, jumping: _jumpSpeed != 0))
        {
            _enemyFiring = true;
            _session.Log.PrintLine("Alien fires!");
            return;
        }

        CompleteFrontPoll(readKey, clearKeys);
    }

    /// <summary>Ends the current front-view BIOS delay and dispatches input after an enemy attack.</summary>
    public void FinishFrontPause(Func<byte> readKey, Action clearKeys)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(clearKeys);
        if (ShowingAce && !AwaitingAceAcknowledgement)
        {
            clearKeys();
            _aceAcknowledgementPolls = AceAcknowledgementPollLimit;
        }
        else if (_enemyFiring)
        {
            _enemyFiring = false;
            if (_front.FinishAttack())
            {
                _session.TakeEnemyHit();
            }

            if (PendingReturn is null)
            {
                CompleteFrontPoll(readKey, clearKeys);
            }
        }
    }

    // 0f3b: probe once, then loop on zero with a post-incremented counter through 10,000.
    /// <summary>Consumes one acknowledgement probe without dispatching the key as a command.</summary>
    public void PollAceAcknowledgement(Func<byte> readKey, Action clearKeys)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(clearKeys);
        if (!AwaitingAceAcknowledgement)
        {
            return;
        }

        if (readKey() != 0)
        {
            // The DOS key reader flushes the remaining BIOS buffer when a recognized key is read.
            clearKeys();
        }
        else if (--_aceAcknowledgementPolls != 0)
        {
            return;
        }

        _aceAcknowledgementPolls = 0;
        ShowingAce = false;
        _front.FinishAce(_session.Enemies);
    }

    private void CompleteFrontPoll(Func<byte> readKey, Action clearKeys)
    {
        _frontPollOpen = false;
        if (_jumpSpeed != 0)
        {
            FinishJumpPoll(clearKeys);
            return;
        }

        DispatchKey(readKey());
        if (ShowingAce)
        {
            clearKeys();
        }
    }

    private string ToggleView()
    {
        if (IsFrontView)
        {
            if (_session.Enemies != 0)
            {
                return "Enemy vessels nearby!";
            }

            _session.LeaveFront();
            Redraw();
        }
        else
        {
            if (AtBerth(_session.Flight))
            {
                return "Cannot change view at a berth.";
            }

            if (Fuel == 0)
            {
                return "Out of fuel.";
            }

            _session.EnterFront();
            _front.Redraw();
        }

        return string.Empty;
    }

    private void DispatchFrontKey(byte key)
    {
        SpaceCommand command = SpaceKeyboard.Decode(key, frontView: true);
        Say(command switch
        {
            SpaceCommand.Pass => PassFront(),
            SpaceCommand.ToggleView => ToggleView(),
            SpaceCommand.Speed => _session.SetSpeed(key - '0') ? string.Empty : "Not enough fuel.",
            SpaceCommand.Left or SpaceCommand.Right or SpaceCommand.Up or SpaceCommand.Down => AimFront(command),
            SpaceCommand.Fire => FireFront(),
            SpaceCommand.ToggleSound => _session.ToggleSound() ? "Sound on" : "Sound off",
            SpaceCommand.Hyperjump => StartJump(),
            SpaceCommand.Scan => StartScan(),
            SpaceCommand.Stats => StartStats(),
            _ => Reject(key, command)
        });
    }

    private string PassFront()
    {
        _front.Pass();
        return "Pass";
    }

    private string AimFront(SpaceCommand command)
    {
        if (!_session.SpendAimFuel())
        {
            return "Not enough fuel.";
        }

        _front.Aim(command);
        return string.Empty;
    }

    // 2252: "Fire!" is printed first, then sound 8 for the beam and sound 2 for a hit. "Hit!!!" and the still-an-ace line
    // are printed by SpaceSession.Fire.
    private string FireFront()
    {
        _session.Log.PrintLine("Fire!");
        var shot = _front.Fire(_session);
        if (shot == SpaceShot.Ace)
        {
            ShowingAce = true;
            _scene.DrawAcePanel();
        }

        return shot == SpaceShot.Blocked ? "Thou hast not enough fuel!" : string.Empty;
    }
}
