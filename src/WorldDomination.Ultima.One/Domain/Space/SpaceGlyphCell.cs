namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>A frame-title cap drawn at an 8 × 8 text cell by SPACE's <c>5662</c> or <c>5704</c>.</summary>
/// <param name="Column">Text column (pixel x / 8).</param>
/// <param name="Row">Text row (pixel y / 8).</param>
/// <param name="PointRight">True for ► (5662), false for ◄ (5704).</param>
public readonly record struct SpaceGlyphCell(int Column, int Row, bool PointRight);
