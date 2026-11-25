using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// What <see cref="InputRouter"/> reads from and asks of its host: the live sessions and the few effects (redraw,
/// clocks, dialogs) that belong to the windowing layer.
/// </summary>
public interface IInputHost
{
    /// <summary>The launcher session (the loading screen and the menu).</summary>
    LauncherSession Launcher { get; }

    /// <summary>The GEN session, or null while the launcher runs.</summary>
    GenSession? Gen { get; }

    /// <summary>The OUT session, or null before the game starts.</summary>
    OutSession? Out { get; }

    /// <summary>The MONDAIN encounter, or null when none is running.</summary>
    MondainSession? Mondain { get; }

    /// <summary>The MONDAIN intro, or null when none is running.</summary>
    MondainIntro? MondainIntro { get; }

    /// <summary>True when the SPACE assets failed to load; SPACE keys are then dropped.</summary>
    bool SpaceLoadFailed { get; }

    /// <summary>BIOS ticks since the MONDAIN ending started, or null before it has.</summary>
    long? MondainEndingTicks { get; }

    /// <summary>Any key ends the loading wait.</summary>
    void SkipLoading();

    /// <summary>Runs the OUT timer ticks that are due.</summary>
    void AdvanceOut(OutSession session);

    /// <summary>Draws the current state.</summary>
    void Redraw();

    /// <summary>Starts OUT from a finished GEN session.</summary>
    void StartOut(GenSession gen, OutHandoff handoff);

    /// <summary>The GEN screen changed (the host updates its title).</summary>
    void GenChanged(GenSession gen);

    /// <summary>Shows the OUT save failure to the player (a host dialog).</summary>
    void ShowOutSaveError(string problem);

    /// <summary>Restarts the MONDAIN poll clock.</summary>
    void RestartMondainPollClock();

    /// <summary>Starts the screen flash that follows a MONDAIN command.</summary>
    void StartMondainFlash(MondainSession encounter);

    /// <summary>Restarts the MONDAIN ending clock.</summary>
    void RestartMondainEndingClock();
}
