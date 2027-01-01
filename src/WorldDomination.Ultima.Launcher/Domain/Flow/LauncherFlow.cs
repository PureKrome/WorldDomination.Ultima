namespace WorldDomination.Ultima.Launcher.Domain.Flow;

/// <summary>Where the launcher is in choosing and starting a game (U1-10).</summary>
public enum FlowStep
{
    /// <summary>The game list.</summary>
    GameList,

    /// <summary>The chosen game's options menu is open.</summary>
    OptionsMenu,

    /// <summary>The game should be started now (with <c>--game-dir</c>); call <see cref="LauncherFlow.Finish"/> when it has been.</summary>
    Starting
}

/// <summary>
/// The launcher's flow (U1-10): choose a game, then show its options menu unless "Skip this menu" is set for it, then start. The Options action
/// always opens the menu, even when it is skipped. Plain state, no UI; an out-of-order call is a bug and throws.
/// </summary>
/// <param name="isMenuSkipped">Whether "Skip this menu" is set for a game id; read each time a game is chosen.</param>
public sealed class LauncherFlow(Func<string, bool> isMenuSkipped)
{
    /// <summary>The current step.</summary>
    public FlowStep Step { get; private set; } = FlowStep.GameList;

    /// <summary>The game the flow is about, or null on the game list.</summary>
    public string? GameId { get; private set; }

    /// <summary>The player chose a game to play: start it when its menu is skipped, else open the menu.</summary>
    public FlowStep Choose(string gameId)
    {
        RequireStep(FlowStep.GameList);
        GameId = gameId;
        Step = isMenuSkipped(gameId) ? FlowStep.Starting : FlowStep.OptionsMenu;
        return Step;
    }

    /// <summary>The Options action on a game: open its menu whether or not it is skipped.</summary>
    public FlowStep OpenOptions(string gameId)
    {
        RequireStep(FlowStep.GameList);
        GameId = gameId;
        Step = FlowStep.OptionsMenu;
        return Step;
    }

    /// <summary>The player pressed Start in the options menu.</summary>
    public FlowStep StartFromMenu()
    {
        RequireStep(FlowStep.OptionsMenu);
        Step = FlowStep.Starting;
        return Step;
    }

    /// <summary>The player closed the options menu without starting.</summary>
    public FlowStep CloseMenu()
    {
        RequireStep(FlowStep.OptionsMenu);
        return Reset();
    }

    /// <summary>The game was started (or could not be); back to the list.</summary>
    public FlowStep Finish()
    {
        RequireStep(FlowStep.Starting);
        return Reset();
    }

    private FlowStep Reset()
    {
        GameId = null;
        Step = FlowStep.GameList;
        return Step;
    }

    private void RequireStep(FlowStep expected)
    {
        if (Step != expected)
        {
            throw new InvalidOperationException($"The launcher is at {Step}, not {expected}.");
        }
    }
}
