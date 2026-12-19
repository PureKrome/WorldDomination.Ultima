namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>The result of one step.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Effects">The sounds and texts the host should produce.</param>
/// <param name="Fault">The failure, when <paramref name="Outcome"/> is <see cref="StepOutcome.Faulted"/>.</param>
public sealed record StepResult(StepOutcome Outcome, StepEffects Effects = StepEffects.None, OverworldFault? Fault = null);
