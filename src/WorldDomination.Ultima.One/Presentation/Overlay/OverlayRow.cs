namespace WorldDomination.Ultima.One.Presentation.Overlay;

/// <summary>One option line of the in-game overlay, ready to draw.</summary>
/// <param name="Label">The option's label from the descriptor.</param>
/// <param name="Value">The current value as text, without the change arrows.</param>
/// <param name="CanChange">False for a line that is shown greyed and cannot be changed here.</param>
/// <param name="Note">The short note after the value, such as "change from the launcher"; empty for none.</param>
public sealed record OverlayRow(string Label, string Value, bool CanChange, string Note);
