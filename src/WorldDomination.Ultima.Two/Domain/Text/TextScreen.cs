namespace WorldDomination.Ultima.Two.Domain.Text;

/// <summary>
/// The 40 x 25 BIOS text screen (mode 1) with the cursor state of <c>ULTIMAII.EXE</c>: column <c>[2e]</c>, row <c>[2f]</c>, colour <c>[23e]</c>, width
/// <c>[31]</c> and left margin <c>[54f]</c>. It reproduces <c>text_mode</c> (<c>4a1c</c>), <c>set_cursor_xy</c> (<c>51eb</c>), <c>put_char</c> (<c>5003</c>),
/// <c>print_inline_text</c> (<c>4fdf</c>) and <c>print_bcd_byte</c> (<c>53b5</c>). It is also the caption layer drawn over the CGA pictures of the demo.
/// Evidence: docs/ultima2/exe/ULTIMAII-boot.md and docs/ultima2/symbols/ULTIMAII.EXE.csv.
/// </summary>
public sealed class TextScreen
{
    /// <summary>Screen width in characters: <c>[31]</c> = <c>0x28</c> (<c>4a2f</c>).</summary>
    public const int Columns = 40;

    /// <summary>Screen height in characters (BIOS mode 1; the demo captions use row 24).</summary>
    public const int Rows = 25;

    /// <summary>The first row of the scrolled window: <c>CX</c> = <c>0x1400</c> (<c>5027</c>).</summary>
    public const int ScrollTopRow = 0x14;

    /// <summary>The last row of the scrolled window: <c>DH</c> = <c>0x17</c> (<c>502a</c>); a line feed on row <see cref="ScrollLimitRow"/> scrolls it.</summary>
    public const int ScrollBottomRow = 0x17;

    /// <summary>The row at which a line feed scrolls instead of advancing: <c>CMP [2f],0x18</c> (<c>501e</c>).</summary>
    public const int ScrollLimitRow = 0x18;

    /// <summary>White on black, the colour <c>set_text_colour_white</c> (<c>53d9</c>) stores in <c>[23e]</c>.</summary>
    public const byte WhiteAttribute = 0x0f;

    /// <summary>Black on grey: the colour <c>53df</c> stores in <c>[23e]</c> when <c>[478]</c> is 0, which it is after <c>text_mode</c> (<c>4a34</c>).</summary>
    public const byte NumberAttribute = 0x70;

    private const byte AsciiMask = 0x7f;
    private const byte CarriageReturn = 0x0d;
    private const byte LineFeed = 0x0a;
    private const byte DigitZero = 0x30;
    private const int BcdNibbleBits = 4;
    private const int BcdNibbleMask = 0x0f;

    private readonly byte[] _characters = new byte[Columns * Rows];
    private readonly byte[] _attributes = new byte[Columns * Rows];

    /// <summary>The cursor column, <c>[2e]</c>.</summary>
    public int Column { get; set; }

    /// <summary>The cursor row, <c>[2f]</c>.</summary>
    public int Row { get; set; }

    /// <summary>
    /// The window width <c>[31]</c>: the last column a character may be written to before the cursor wraps, and the right edge of the scrolled window (<c>502c</c>).
    /// <c>text_mode</c> sets <c>0x28</c>; <c>draw_status_panel</c> sets <c>0x1d</c> (<c>5196</c>), so the status text to the right does not scroll.
    /// </summary>
    public int Width { get; set; } = Columns;

    /// <summary>The left margin <c>[54f]</c>: where a carriage return or a wrap puts the cursor. The data image holds 0; only the status screen sets 1.</summary>
    public int LeftMargin { get; set; }

    /// <summary>The colour of the next character, <c>[23e]</c>.</summary>
    public byte Attribute { get; set; } = WhiteAttribute;

    /// <summary><c>text_mode</c> (<c>4a1c</c>): clears the screen, puts the cursor at (0, 0) and the colour back to white.</summary>
    public void Reset()
    {
        Array.Clear(_characters);
        Array.Clear(_attributes);
        Column = 0;
        Row = 0;
        Width = Columns;
        LeftMargin = 0;
        Attribute = WhiteAttribute;
    }

    /// <summary><c>set_cursor_xy</c> (<c>51eb</c>): the column in <c>DI</c>, the row in <c>SI</c>.</summary>
    public void SetCursor(int column, int row)
    {
        Column = column;
        Row = row;
    }

    /// <summary>The character at a cell: 0 where nothing was written. A cell holds the byte the game wrote (low 7 bits).</summary>
    public byte CharacterAt(int column, int row) => _characters[(row * Columns) + column];

    /// <summary>The colour at a cell.</summary>
    public byte AttributeAt(int column, int row) => _attributes[(row * Columns) + column];

    /// <summary>One row as text, 40 characters: unwritten cells and NUL read as spaces.</summary>
    public string RowText(int row)
    {
        var chars = new char[Columns];
        for (int column = 0; column < Columns; column++)
        {
            byte value = _characters[(row * Columns) + column];
            chars[column] = value == 0 ? ' ' : (char)value;
        }

        return new string(chars);
    }

    /// <summary>
    /// <c>put_char</c> (<c>5003</c>). The value is masked to 7 bits. CR and LF both go to the left margin of the next row (a bare CR also moves down: <c>500d</c> falls into
    /// <c>501a</c>); a LF alone moves down without changing the column. Anything else is written at the cursor with the current colour and advances the column; past the
    /// last column (<c>CMP [31],[2e]</c>, <c>JC</c>, <c>5051</c>) it returns to the margin and moves down. Reaching row <see cref="ScrollLimitRow"/> scrolls rows
    /// <see cref="ScrollTopRow"/> to <see cref="ScrollBottomRow"/> up one line and stays on <see cref="ScrollBottomRow"/>.
    /// </summary>
    public void PutChar(byte value)
    {
        byte masked = (byte)(value & AsciiMask);
        if (masked == CarriageReturn)
        {
            Column = LeftMargin;
            LineDown();
        }
        else if (masked == LineFeed)
        {
            LineDown();
        }
        else
        {
            Write(masked);
            Column++;
            if (Width < Column)
            {
                Column = LeftMargin;
                LineDown();
            }
        }
    }

    /// <summary><c>print_inline_text</c> (<c>4fdf</c>): puts each character of the text, which is 7-bit ASCII (the game's inline strings).</summary>
    public void Print(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (char c in text)
        {
            PutChar((byte)c);
        }
    }

    /// <summary><c>print_bcd_byte</c> (<c>53b5</c>): the high nibble then the low nibble as two digits (<c>OR AL,0x30</c>).</summary>
    public void PrintBcd(byte value)
    {
        PutChar((byte)((value >> BcdNibbleBits) | DigitZero));
        PutChar((byte)((value & BcdNibbleMask) | DigitZero));
    }

    /// <summary>Writes 40 spaces from the left edge of a row in the current colour: the routine at <c>53a0</c> that <c>clear_caption_rows</c> (<c>538f</c>) calls for rows 23 and 24.</summary>
    public void FillRowWithSpaces(int row)
    {
        Column = 0;
        Row = row;
        for (int i = 0; i < Columns; i++)
        {
            PutChar((byte)' ');
        }
    }

    // The original also writes at column 40: INT 10h AH=9 is called before the wrap test (5048-5055), and on a real 40-column BIOS page that cell is column 0 of the next row.
    // The port drops it, which is not evidenced; no ported string reaches column 40 (the longest caption ends at column 36), so it cannot be seen today.
    private void Write(byte masked)
    {
        if (Column < Columns && Row < Rows)
        {
            _characters[(Row * Columns) + Column] = masked;
            _attributes[(Row * Columns) + Column] = Attribute;
        }
    }

    private void LineDown()
    {
        Row++;
        if (Row != ScrollLimitRow)
        {
            return;
        }

        // INT 10h AH=6 with DL = [31]: only columns 0 to [31] move.
        int scrolled = Math.Min(Width + 1, Columns);
        for (int row = ScrollTopRow; row < ScrollBottomRow; row++)
        {
            Array.Copy(_characters, (row + 1) * Columns, _characters, row * Columns, scrolled);
            Array.Copy(_attributes, (row + 1) * Columns, _attributes, row * Columns, scrolled);
        }

        Array.Clear(_characters, ScrollBottomRow * Columns, scrolled);
        Array.Clear(_attributes, ScrollBottomRow * Columns, scrolled);
        Row = ScrollBottomRow;
    }
}
