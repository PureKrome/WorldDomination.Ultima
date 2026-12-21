using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The result of <see cref="RocketLaunch.Launch"/>.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Text">What the command printed before the flight, including the command echo.</param>
/// <param name="Flight">The flight when <paramref name="Outcome"/> is <see cref="LaunchOutcome.Flying"/>.</param>
/// <param name="Fault">The file fault when <paramref name="Outcome"/> is <see cref="LaunchOutcome.Faulted"/>.</param>
public sealed record LaunchResult(LaunchOutcome Outcome, string Text, SpaceFlight? Flight = null, OverworldFault? Fault = null);
