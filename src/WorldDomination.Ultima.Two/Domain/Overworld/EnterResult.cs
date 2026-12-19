namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>The result of the <c>E</c>nter command.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Entered">The sub-map entered, when <paramref name="Outcome"/> is <see cref="EnterOutcome.Entered"/>.</param>
/// <param name="SignEra">For a sign: which of the five era texts it shows, <c>min([49], 4)</c> (<c>353a-354f</c>: era 0 to 3 pick one text each, anything else the last).</param>
/// <param name="Fault">The failure, when <paramref name="Outcome"/> is <see cref="EnterOutcome.Faulted"/>.</param>
public sealed record EnterResult(EnterOutcome Outcome, SubMapKind? Entered = null, byte SignEra = 0, OverworldFault? Fault = null);
