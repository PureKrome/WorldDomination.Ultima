using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>A completed finale. Victory never produces an OUT transfer.</summary>
public abstract record MondainOutcome
{
    private MondainOutcome() { }

    /// <summary>Present the ending and stop dispatching gameplay.</summary>
    public sealed record Victory : MondainOutcome;

    /// <summary>OUT's death entry (the DOS <c>M</c> argument), not a slot save.</summary>
    public sealed record Defeat(OutTransfer Outlook) : MondainOutcome;
}
