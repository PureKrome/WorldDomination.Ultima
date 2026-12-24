namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The result of <see cref="PlaneFlight.Launch"/>.</summary>
/// <param name="Text">What the command printed, including the command echo; <c>\r</c> is a new line.</param>
/// <param name="Flight">The flight, or null when the BRASS BUTTON is missing; the command then ends through <c>0a30</c> (the beep, <c>3a42</c>).</param>
public sealed record PlaneLaunchResult(string Text, PlaneFlight? Flight);
