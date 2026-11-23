namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Text drawn at an 8 × 8 text cell, as SPACE's <c>52f1</c> and <c>535e</c> do.</summary>
/// <param name="Column">Text column (pixel x / 8).</param>
/// <param name="Row">Text row (pixel y / 8).</param>
/// <param name="Text">The text; it continues to the right.</param>
/// <param name="Color">The color slot.</param>
public readonly record struct SpaceTextCell(int Column, int Row, string Text, SpaceTextColor Color);
