namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>Results of the overworld attack command and its direction prompt.</summary>
public enum OutAttackResult
{
    /// <summary>The command is not supported in the current state.</summary>
    Unavailable,
    /// <summary>The readied item has no attack range.</summary>
    CannotAttack,
    /// <summary>The original command is waiting for a direction.</summary>
    AwaitingDirection,
    /// <summary>The direction prompt was dismissed or timed out.</summary>
    Cancelled,
    /// <summary>The ray found no target.</summary>
    NoTarget,
    /// <summary>The hit roll failed.</summary>
    Missed,
    /// <summary>The hit damaged a monster.</summary>
    Hit,
    /// <summary>The hit killed a monster and paid its rewards.</summary>
    Killed
}
