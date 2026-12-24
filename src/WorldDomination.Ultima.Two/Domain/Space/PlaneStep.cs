using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The result of <see cref="PlaneFlight.Step"/>.</summary>
/// <param name="Outcome">What happened; anything but <see cref="PlaneOutcome.Flying"/> ends the flight.</param>
/// <param name="Text">What the round printed; <c>\r</c> is a new line.</param>
/// <param name="Fault">The file fault when <paramref name="Outcome"/> is <see cref="PlaneOutcome.Faulted"/>.</param>
public sealed record PlaneStep(PlaneOutcome Outcome, string Text, OverworldFault? Fault = null);
