using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>Which MONDAIN prompt is open: the attack or cast direction, or the ready (R) equipment prompt.</summary>
public enum MondainPromptKind
{
    /// <summary>No prompt is open.</summary>
    None,

    /// <summary>The attack direction prompt (A).</summary>
    Attack,

    /// <summary>The cast direction prompt (C).</summary>
    Cast,

    /// <summary>The ready prompt (R).</summary>
    Ready
}

/// <summary>
/// Everything <see cref="FrameComposer"/> reads to draw one frame: the live sessions and the few host-held values
/// (the OUT cursor phase, the MONDAIN prompt and flash) that DOS keeps in globals. The host sets the members it owns
/// before each compose; nothing here depends on a windowing library.
/// </summary>
public sealed class FrameScene(LauncherSession session)
{
    private const int MondainCursorMaxPromptColumns = 30, MondainIdleCursorColumn = 15, MondainCursorRow = 24;

    /// <summary>Gets the launcher session, which owns the intro screens and the palette.</summary>
    public LauncherSession Session { get; } = session ?? throw new ArgumentNullException(nameof(session));

    /// <summary>Gets or sets the GEN session, or null while the launcher intro runs.</summary>
    public GenSession? Gen { get; set; }

    /// <summary>Gets or sets the GEN text, set together with <see cref="Gen"/>.</summary>
    public GenText? GenText { get; set; }

    /// <summary>Gets or sets the OUT session, or null before GEN hands off to it.</summary>
    public OutSession? Out { get; set; }

    /// <summary>Gets or sets the OUT cursor shape phase (c655), 0 to 3.</summary>
    public int OutCursorPhase { get; set; }

    /// <summary>Gets or sets the shape of GEN's key-wait cursor last drawn (DS:09fe, 0 to 3; 4 or -1 draws nothing).</summary>
    public int GenCursorShape { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether the "Yes" echo of the save prompt (0d50) is on screen.</summary>
    public bool GenEcho { get; set; }

    /// <summary>Gets or sets the SPACE flight session, or null before the lift-off countdown completes.</summary>
    public SpaceFlightSession? Space { get; set; }

    /// <summary>Gets or sets the message shown when the SPACE assets could not be loaded.</summary>
    public string? SpaceLoadError { get; set; }

    /// <summary>Gets or sets the SPACE lift-off countdown (3a4e), or null when none runs.</summary>
    public SpaceLiftOff? SpaceLiftOff { get; set; }

    /// <summary>Gets or sets the MONDAIN encounter, or null before it starts.</summary>
    public MondainSession? Mondain { get; set; }

    /// <summary>Gets or sets the MONDAIN assets.</summary>
    public MondainAssets? MondainAssets { get; set; }

    /// <summary>Gets or sets the message shown when the MONDAIN assets could not be loaded.</summary>
    public string? MondainLoadError { get; set; }

    /// <summary>Gets or sets the adapter MONDAIN runs on.</summary>
    public VideoAdapter MondainAdapter { get; set; }

    /// <summary>Gets or sets the open MONDAIN prompt.</summary>
    public MondainPromptKind MondainPrompt { get; set; }

    /// <summary>Gets or sets the equipment kind chosen at the ready prompt, or null before one is chosen.</summary>
    public MondainEquipment? MondainEquipment { get; set; }

    /// <summary>Gets or sets the MONDAIN introduction dialogs.</summary>
    public MondainIntro? MondainIntro { get; set; }

    /// <summary>Gets or sets the MONDAIN Ztats screens, or null when none shows.</summary>
    public MondainStats? MondainStats { get; set; }

    /// <summary>Gets or sets the index of the Ztats page on screen.</summary>
    public int MondainStatsPage { get; set; }

    /// <summary>Gets or sets whether the 4031 flash palette is on screen.</summary>
    public bool MondainFlashing { get; set; }

    /// <summary>Gets or sets the MONDAIN cursor shape phase (4b3e).</summary>
    public int MondainCursorPhase { get; set; }

    /// <summary>
    /// Gets whether SPACE's lift-off countdown runs over OUT's last frame. 3ade sets no video mode and clears nothing
    /// before the countdown (3a4e), so OUT's frame stays on screen under it until the first SPACE draw.
    /// </summary>
    public bool ShowsSpaceLiftOffOverOut => Out?.PendingSpaceDeparture is not null && Space is null && SpaceLoadError is null;

    /// <summary>Gets whether the SPACE flight view (or its load error) is on screen.</summary>
    public bool ShowsSpaceView => Out?.PendingSpaceDeparture is not null && !ShowsSpaceLiftOffOverOut;

    /// <summary>
    /// Gets where DOS waits for a key with the MONDAIN cursor shown (4aa5 with the text colour): after the prompt text.
    /// </summary>
    /// <returns>The text column and row, or null when no cursor shows.</returns>
    public (int Column, int Row)? MondainCursorCell()
    {
        if (MondainLoadError is not null || Mondain is not { } encounter || MondainAssets is null)
        {
            return null;
        }

        if (MondainIntro is { IsComplete: false } intro)
        {
            return (1 + Math.Min(intro.Prompt.Length, MondainCursorMaxPromptColumns), MondainCursorRow);
        }

        if (MondainStats is { } stats)
        {
            return (1 + Math.Min(stats.Prompt.Length, MondainCursorMaxPromptColumns), MondainCursorRow);
        }

        if (encounter.Ending is not null || encounter.Outcome is not null)
        {
            return null;
        }

        string? prompt = MondainPrompt switch
        {
            MondainPromptKind.Attack => encounter.AttackPrompt,
            MondainPromptKind.Cast => encounter.CastPrompt,
            MondainPromptKind.Ready => MondainEquipment is null ? encounter.ReadyPromptFor(null) : null,
            _ => string.Empty
        };

        // 420b puts the cursor at column 15 while the item letter is read; the idle cursor follows the marker.
        return prompt is null
            ? (MondainIdleCursorColumn, MondainCursorRow)
            : (1 + Math.Min(prompt.Length, MondainCursorMaxPromptColumns), MondainCursorRow);
    }
}
