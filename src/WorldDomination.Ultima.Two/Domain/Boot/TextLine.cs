namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>A string the game prints at a fixed screen position: the code stores the column in <c>[2e]</c> and the row in <c>[2f]</c>, then calls <c>print_inline_text</c>.</summary>
/// <param name="Column">The column, 0 to 39.</param>
/// <param name="Row">The row, 0 to 24.</param>
/// <param name="Text">The inline text, without its NUL terminator.</param>
public sealed record TextLine(int Column, int Row, string Text);
