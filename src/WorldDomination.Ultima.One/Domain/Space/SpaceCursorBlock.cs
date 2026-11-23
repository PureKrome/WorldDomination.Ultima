namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>The blinking 8 × 8 input cursor SPACE draws at the text cursor (<c>6ad8</c>).</summary>
/// <param name="Column">Text column (pixel x / 8).</param>
/// <param name="Row">Text row (pixel y / 8).</param>
/// <param name="Rows">Eight row bitmaps, least significant bit leftmost; lit pixels use the ordinary text colour.</param>
public sealed record SpaceCursorBlock(int Column, int Row, IReadOnlyList<byte> Rows);
