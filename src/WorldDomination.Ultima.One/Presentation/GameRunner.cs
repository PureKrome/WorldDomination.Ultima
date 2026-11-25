using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// Drives the game clocks for any host: the launcher intro, GEN's key wait, OUT's timer ticks, SPACE's polls and MONDAIN's polls.
/// The host calls <see cref="Advance"/> from its own loop (a WinForms timer or a MonoGame update). Every duration comes
/// from the injected <see cref="TimeProvider"/> through <see cref="GameClock"/>, so tests step time exactly and
/// <see cref="Pause"/> freezes every clock together. The sessions live in the <see cref="FrameScene"/>.
/// </summary>
public sealed partial class GameRunner
{
    private const int OutCursorTicksPerPhase = 3, OutCursorPhases = 4;

    /// <summary>The minimum time the loading screen stays up (port-only; any key skips the wait).</summary>
    public static readonly TimeSpan MinimumLoadingTime = TimeSpan.FromSeconds(3);

    private readonly LauncherSession _session;
    private readonly IGameHost _host;
    private readonly InputRouter _input;
    private readonly Func<string, int, byte[]> _readAsset;
    private long? _loadingStart, _launcherStart;
    private bool _loadingSkipped;
    private long _outClockStart;

    /// <summary>Initializes a new instance of the <see cref="GameRunner"/> class.</summary>
    /// <param name="session">The launcher session.</param>
    /// <param name="scene">The scene that holds the live sessions and that the host draws.</param>
    /// <param name="time">The time source for every clock.</param>
    /// <param name="host">The host callbacks.</param>
    /// <param name="input">The input router that owns the keyboard buffers and the MONDAIN prompt state.</param>
    /// <param name="speaker">The PC speaker queue that the sounds of every mode are played into.</param>
    /// <param name="readAsset">Reads a bounded prefix of a game file (name, length) for SPACE and MONDAIN.</param>
    public GameRunner(
        LauncherSession session,
        FrameScene scene,
        TimeProvider time,
        IGameHost host,
        InputRouter input,
        PcSpeakerQueue speaker,
        Func<string, int, byte[]> readAsset)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        Scene = scene ?? throw new ArgumentNullException(nameof(scene));
        Clock = new GameClock(time);
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _input = input ?? throw new ArgumentNullException(nameof(input));
        Speaker = speaker ?? throw new ArgumentNullException(nameof(speaker));
        _readAsset = readAsset ?? throw new ArgumentNullException(nameof(readAsset));
    }

    /// <summary>Gets the scene the runner updates and the host draws.</summary>
    public FrameScene Scene { get; }

    /// <summary>Gets the PC speaker queue.</summary>
    public PcSpeakerQueue Speaker { get; }

    /// <summary>Gets the game clock.</summary>
    public GameClock Clock { get; }

    /// <summary>Gets the launcher ticks processed so far (18.2 a second after loading).</summary>
    public long ProcessedLauncherTicks { get; private set; }

    /// <summary>Gets the OUT timer ticks processed since OUT last started or resumed.</summary>
    public long ProcessedOutTicks { get; private set; }

    /// <summary>Gets a value indicating whether every clock is frozen.</summary>
    public bool IsPaused => Clock.IsPaused;

    /// <summary>Freezes every clock, including OUT's idle-pass poll count; <see cref="Advance"/> does nothing meanwhile.</summary>
    public void Pause() => Clock.Pause();

    /// <summary>Unfreezes the clocks. The time spent paused is not counted, so nothing catches up.</summary>
    public void Resume() => Clock.Resume();

    /// <summary>Starts the loading screen's minimum-time clock, once the window is shown.</summary>
    public void StartLoading() => _loadingStart = Clock.Timestamp;

    /// <summary>Skips the rest of the loading screen's minimum time (any key).</summary>
    public void SkipLoading() => _loadingSkipped = true;

    /// <summary>Restarts OUT's tick count, when OUT starts or resumes from SPACE or MONDAIN.</summary>
    public void RestartOutClock()
    {
        _outClockStart = Clock.Timestamp;
        ProcessedOutTicks = 0;
    }

    /// <summary>Asks the host to redraw the scene now (after the overlay closes or the character is edited, when nothing else would).</summary>
    public void RedrawScene() => _host.Redraw();

    /// <summary>Sets what the host draws that depends on the clock; call it before each compose.</summary>
    public void PrepareFrame()
    {
        SyncInputState();
        Scene.MondainFlashing = MondainFlashing;
    }

    // The scene mirrors the input router state that the composer draws; the router stays its only owner.
    private void SyncInputState()
    {
        Scene.MondainPrompt = _input.MondainPrompt switch
        {
            HostKey.A => MondainPromptKind.Attack,
            HostKey.C => MondainPromptKind.Cast,
            HostKey.R => MondainPromptKind.Ready,
            _ => MondainPromptKind.None
        };
        Scene.MondainEquipment = _input.MondainEquipment;
        Scene.MondainStats = _input.MondainStats;
        Scene.MondainStatsPage = _input.MondainStatsPage;
    }

    /// <summary>Runs every tick, poll and wait that is due at the clock's current time, for the mode on screen.</summary>
    public void Advance()
    {
        if (Clock.IsPaused)
        {
            return;
        }

        if (Scene.Out is { } outSession)
        {
            if (outSession.PendingSpaceDeparture is { } departure)
            {
                AdvanceSpace(outSession, departure);
            }
            else if (outSession.PendingMondainDeparture is { } finale)
            {
                AdvanceMondain(outSession, finale);
            }
            else
            {
                AdvanceOut(outSession);
            }

            return;
        }

        if (Scene.Gen is { } gen)
        {
            AdvanceGen(gen);
            return;
        }

        AdvanceLauncher();
    }

    /// <summary>Catches OUT's DOS timer ticks up to the clock, running the typed-ahead keys after each; the host calls it before a key.</summary>
    /// <param name="session">The OUT session.</param>
    public void AdvanceOut(OutSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        long ticks = Clock.BiosTicksSince(_outClockStart);
        bool redraw = false;
        while (ProcessedOutTicks < ticks)
        {
            ProcessedOutTicks++;
            redraw |= session.AdvanceDosTimerTick();
            _input.DrainOutTypeAhead(session);
        }

        // c655: the cursor shape changes every three timer ticks (the delay of the b97f and a81d polls).
        int phase = (int)(ProcessedOutTicks / OutCursorTicksPerPhase % OutCursorPhases);
        if (phase != Scene.OutCursorPhase)
        {
            Scene.OutCursorPhase = phase;
            redraw |= session.CursorCell is not null;
        }

        if (redraw)
        {
            _host.Redraw();
        }
    }

    private void AdvanceLauncher()
    {
        if (_session.Phase == LauncherPhase.Loading)
        {
            // Port-only: keep the loading screen visible for a minimum time; any key skips the wait.
            var loaded = _loadingStart is { } started ? Clock.Elapsed(started) : TimeSpan.Zero;
            if (!_loadingSkipped && loaded < MinimumLoadingTime)
            {
                return;
            }

            _session.Start(_host.ReadCastleFile(_session.Adapter));
            _launcherStart = Clock.Timestamp;
            _host.Redraw();
            return;
        }

        long tick = (long)(Clock.Elapsed(_launcherStart ?? Clock.Timestamp).TotalSeconds * LauncherSession.TicksPerSecond);
        bool redraw = false;
        while (ProcessedLauncherTicks < tick)
        {
            ProcessedLauncherTicks++;
            redraw |= _session.Tick();
            if (_session.Handoff is { } handoff)
            {
                _host.StartGen(handoff);
                _host.Redraw();
                return;
            }
        }

        if (redraw)
        {
            _host.Redraw();
        }
    }
}
