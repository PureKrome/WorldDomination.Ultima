using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>What happened when the running game was asked to use a changed option value.</summary>
public enum OptionApplyOutcome
{
    /// <summary>The running game now uses the value.</summary>
    Applied,

    /// <summary>The value is saved and is used the next time the game starts; the overlay says so.</summary>
    AppliesOnRestart
}

/// <summary>
/// The live-apply registry of the in-game overlay (U1-11): option id to the code that makes the running game use a new value.
/// An option with no entry is only saved, so it shows "applies on restart". The video adapter is registered that way:
/// the launcher, GEN, OUT, SPACE and MONDAIN sessions are all built around the adapter chosen at start, and reloading
/// them mid-game would change Domain rules (U1-12), so a change takes effect on the next start.
/// </summary>
public sealed class OverlayApplier
{
    private readonly Dictionary<string, Func<OptionValue?, OptionApplyOutcome>> _handlers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Registers the handler for an option id, replacing an earlier one.</summary>
    /// <param name="optionId">The descriptor option id.</param>
    /// <param name="handler">Applies the new value (null means the default is back) and says whether it took effect.</param>
    public void Register(string optionId, Func<OptionValue?, OptionApplyOutcome> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(optionId);
        ArgumentNullException.ThrowIfNull(handler);
        _handlers[optionId] = handler;
    }

    /// <summary>Applies a saved value to the running game.</summary>
    /// <param name="optionId">The descriptor option id.</param>
    /// <param name="value">The new value; null when the option went back to its default.</param>
    /// <returns>Whether the running game uses it now.</returns>
    public OptionApplyOutcome Apply(string optionId, OptionValue? value) =>
        _handlers.TryGetValue(optionId, out var handler) ? handler(value) : OptionApplyOutcome.AppliesOnRestart;
}
