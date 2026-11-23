namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>An arrow cap drawn by GEN 1000:387e (pointing right) or 1000:3920 (pointing left).</summary>
/// <param name="Column">Text column of the 8 x 8 cell.</param>
/// <param name="Row">Text row of the 8 x 8 cell.</param>
/// <param name="PointsRight">True for 387e (glyph 10h), false for 3920 (glyph 11h).</param>
public readonly record struct GenCap(int Column, int Row, bool PointsRight);
