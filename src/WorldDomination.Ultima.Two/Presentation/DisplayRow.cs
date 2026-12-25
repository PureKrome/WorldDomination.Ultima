using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>One row of the settings screen for a window or display choice: a name and its current value, changed to the next value by Space or Enter.</summary>
/// <param name="Title">The choice's name.</param>
/// <param name="Description">What the choice does.</param>
/// <param name="Value">The current value as shown.</param>
/// <param name="Next">The choices with this one moved on to its next value (the last one wraps to the first).</param>
public sealed record DisplayRow(string Title, string Description, Func<DisplaySettings, string> Value, Func<DisplaySettings, DisplaySettings> Next);
