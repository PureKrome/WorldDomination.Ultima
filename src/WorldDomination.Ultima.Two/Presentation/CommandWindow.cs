using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The text under the map view: the command window (rows 20 to 23, columns 0 to <c>[31]</c> = 29) where the commands, their results and the monsters' messages are printed, and the
/// status panel to its right (<c>draw_status_panel</c>, <c>50f9-519e</c>). It writes to a <see cref="TextScreen"/>, which scrolls like <c>put_char</c>. Evidence:
/// docs/ultima2/exe/ULTIMAII-textwindow.md.
/// </summary>
/// <param name="screen">The text cells the frame shows over the map.</param>
public sealed class CommandWindow(TextScreen screen)
{
    /// <summary>The width <c>[31]</c> the status panel leaves behind (<c>5196</c>).</summary>
    public const int Width = 0x1d;

    /// <summary>The row the cursor is left on after the status panel (<c>519b-51a1</c>): the next command line.</summary>
    public const int PromptRow = TextScreen.ScrollBottomRow;

    private const int FlightWidth = 0x1f;
    private const int StatusColumn = 0x1e;
    private const int NoticeColumn = 25;
    private const int HitPointsRow = 0x14;
    private const int FoodRow = 0x15;
    private const int ExperienceRow = 0x16;
    private const int GoldRow = 0x17;
    private const int PeriodRow = 0x18;

    // PLAYER offsets (docs/ultima2/exe/ULTIMAII-state.md): [51]-[52] hit points, [53]-[55] food, [56]-[57] experience, [58]-[59] gold.
    private const int HitPointsOffset = 0x1b;
    private const int FoodOffset = 0x1d;
    private const int ExperienceOffset = 0x20;
    private const int GoldOffset = 0x22;

    // 53df: colour 2 in graphics mode ([478] = 1, set by cga_graphics_mode); magenta in palette 1.
    private const byte LowValueAttribute = 0x02;

    private readonly TextScreen _screen = screen ?? throw new ArgumentNullException(nameof(screen));

    /// <summary>Clears the screen, as a mode change does.</summary>
    public void Reset() => _screen.Reset();

    /// <summary>Prints a text at the cursor. A new line in the text (<c>\n</c>, the Domain's form of <c>0x8d</c>) is the original's carriage return.</summary>
    public void Print(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _screen.Print(text.Replace('\n', '\r'));
    }

    /// <summary>The new line of <c>0a33</c> (<c>MOV AL,0x0d</c>, <c>53f4</c>).</summary>
    public void NewLine() => _screen.Print("\r");

    /// <summary>
    /// <c>draw_status_panel</c> (<c>50f9</c>): <c>H.P.=</c>, <c>FOOD=</c>, <c>EXP.=</c> and <c>GOLD=</c> with four digits each at column 30, rows 20 to 23. Hit points and food
    /// below 100 (a zero high byte) are drawn in colour 2 (<c>511c-5120</c>, <c>5147-514b</c>). Leaves the window 29 wide with the cursor at column 0, row 23.
    /// </summary>
    public void DrawStatus(PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        byte[] player = record.ToBytes();
        _screen.Width = TextScreen.Columns;
        DrawValue(HitPointsRow, "H.P.=", player, HitPointsOffset, warnWhenLow: true);
        DrawValue(FoodRow, "FOOD=", player, FoodOffset, warnWhenLow: true);
        DrawValue(ExperienceRow, "EXP.=", player, ExperienceOffset, warnWhenLow: false);
        DrawValue(GoldRow, "GOLD=", player, GoldOffset, warnWhenLow: false);
        _screen.Width = Width;
        _screen.SetCursor(0, PromptRow);
    }

    /// <summary>
    /// The flight's panel (<c>69d9-6a4b</c>, <c>6fa3-7011</c>): <c>FUEL=</c>, <c>XENO=</c>, <c>YAKO=</c> and <c>ZABO=</c> at column 30, rows 20 to 23, with the values at column 37.
    /// Leaves the window 31 wide with the cursor at column 0, row 23.
    /// </summary>
    public void DrawFlightStatus(byte fuel, byte x, byte y, byte z)
    {
        _screen.Width = TextScreen.Columns;
        DrawReading(HitPointsRow, "  FUEL=", fuel);
        DrawReading(FoodRow, "  XENO=", x);
        DrawReading(ExperienceRow, "  YAKO=", y);
        DrawReading(GoldRow, "  ZABO=", z);
        _screen.Width = FlightWidth;
        _screen.SetCursor(0, PromptRow);
    }

    /// <summary>
    /// The optional time period line (U2-H2, #267): row 24, the row under <c>GOLD=</c>, from the status column. Pass null to leave the row as the original has it, empty. The line is at most
    /// ten characters and ends at column 39, so it never wraps, and row 24 is past the scroll window; the cursor, colour and width are put back as they were. Cells that already hold the text are
    /// not written again.
    /// </summary>
    public void ShowPeriodRow(string? text) => ShowRow(text, StatusColumn);

    /// <summary>
    /// The short notice (#302): row 24 from column 25, at most fifteen characters, over the period line while it shows. Pass null to clear it; the period line can then draw again.
    /// </summary>
    public void ShowNoticeRow(string? text) => ShowRow(text, NoticeColumn);

    private void ShowRow(string? text, int startColumn)
    {
        int length = text?.Length ?? 0;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, TextScreen.Columns - startColumn);
        bool same = true;
        for (int i = 0; i < TextScreen.Columns - startColumn; i++)
        {
            byte expected = i < length ? (byte)text![i] : (byte)0;
            byte actual = _screen.CharacterAt(startColumn + i, PeriodRow);
            same &= (actual == (byte)' ' ? (byte)0 : actual) == (expected == (byte)' ' ? (byte)0 : expected);
        }

        if (same)
        {
            return;
        }

        var (column, row, width, attribute) = (_screen.Column, _screen.Row, _screen.Width, _screen.Attribute);
        _screen.Width = TextScreen.Columns;
        _screen.Attribute = TextScreen.WhiteAttribute;
        _screen.SetCursor(startColumn, PeriodRow);
        for (int i = 0; i < TextScreen.Columns - startColumn; i++)
        {
            _screen.PutChar(i < length ? (byte)text![i] : (byte)' ');
        }

        (_screen.Column, _screen.Row, _screen.Width, _screen.Attribute) = (column, row, width, attribute);
    }

    private void DrawReading(int row, string label, byte value)
    {
        _screen.SetCursor(StatusColumn, row);
        _screen.Print(label);
        _screen.PrintBcd(value);
    }

    private void DrawValue(int row, string label, byte[] player, int offset, bool warnWhenLow)
    {
        _screen.SetCursor(StatusColumn, row);
        _screen.Print(label);
        if (warnWhenLow && player[offset] == 0)
        {
            _screen.Attribute = LowValueAttribute;
        }

        _screen.PrintBcd(player[offset]);
        _screen.PrintBcd(player[offset + 1]);
        _screen.Attribute = TextScreen.WhiteAttribute;
    }
}
