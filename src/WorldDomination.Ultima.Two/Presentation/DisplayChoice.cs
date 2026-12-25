using WorldDomination.Ultima.Two.Domain.Display;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>One row of the settings screen for a window option: a switch or a value that cycles through its choices.</summary>
/// <param name="Title">The option's name.</param>
/// <param name="Description">What the option does.</param>
/// <param name="Get">The current value as shown (upper case); for a switch <c>ON</c> or <c>OFF</c>.</param>
/// <param name="Next">The options with this one moved to the next choice (a switch flips).</param>
/// <param name="IsSwitch">True for an on/off option, drawn with a check box; false for a choice, drawn with its value.</param>
public sealed record DisplayChoice(string Title, string Description, Func<GameDisplay, string> Get, Func<GameDisplay, GameDisplay> Next, bool IsSwitch);
