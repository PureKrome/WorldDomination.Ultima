namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>Where GEN's cursor sits (the BIOS text cursor, read by 413c) and the palette index it is drawn in.</summary>
/// <param name="Column">The text column; the pixel x is 8 times this.</param>
/// <param name="Row">The text row; the pixel y is 8 times this.</param>
/// <param name="Color">The colour the prompt passed to 39c5 (DS:0da6, 0daa or 0dac).</param>
public readonly record struct GenCursorCell(int Column, int Row, byte Color);
