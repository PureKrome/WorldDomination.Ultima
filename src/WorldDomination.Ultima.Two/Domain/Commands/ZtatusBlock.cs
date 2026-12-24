namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>One run of text of the status screen: where <c>set_cursor_xy</c> (<c>51eb</c>) puts the cursor and what is printed from there. A new line is <c>\n</c>.</summary>
public sealed record ZtatusBlock(int Column, int Row, string Text);
