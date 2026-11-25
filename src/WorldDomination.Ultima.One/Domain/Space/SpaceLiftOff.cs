namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>The lift-off countdown that SPACE runs once at startup (3a4e) before its first shield check.</summary>
public sealed class SpaceLiftOff
{
    /// <summary>BIOS timer callbacks the countdown waits after each step that saw no key (3a4e: <c>5b6d(0x12)</c>).</summary>
    public const int TicksPerStep = 18;
    private const int Start = 10;
    private int _number = Start;
    private bool _closing;

    /// <summary>Gets the text log, four rows, oldest first; the countdown prints on the last row.</summary>
    public IReadOnlyList<string> Lines => Log.Lines;

    /// <summary>Gets whether the lift-off line has been printed and flight may start.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>Gets the BIOS timer callbacks to wait before the next <see cref="Step"/>.</summary>
    public int WaitTicks { get; private set; }

    /// <summary>
    /// Gets, for each of the four log rows (text rows 21-24), which row of the screen the log held when SPACE started
    /// (0 = row 21 ... 3 = row 24) its background pixels come from, or -1 once <c>5c82</c> has cleared them. The
    /// scroll moves pixels, so OUT's old rows and the glyphs written on them travel together.
    /// </summary>
    public IReadOnlyList<int> BackgroundRows => _backgroundRows;

    internal SpaceMessageLog Log { get; } = new();
    private readonly int[] _backgroundRows = [0, 1, 2, 3];

    /// <summary>
    /// Runs one countdown step: prints the number, then reads one key. A key stops the countdown after this step;
    /// the closing step then prints the blank line and the lift-off line.
    /// </summary>
    public void Step(Func<byte> readKey)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        if (IsComplete)
        {
            return;
        }

        WaitTicks = 0;
        if (_closing)
        {
            PrintLine(SpaceTexts.EndLine);
            PrintLine(SpaceTexts.LiftedOff);
            IsComplete = true;
            return;
        }

        Log.Print(_number);
        if (_number != 1)
        {
            Log.Print(SpaceTexts.CountdownDots);
        }

        // The key is read once per step and is never dispatched as a command.
        bool keyPressed = readKey() != 0;
        WaitTicks = keyPressed ? 0 : TicksPerStep;
        _number--;
        _closing = _number == 0 || keyPressed;
    }

    // 5b4c then 5c82: the whole four-row window moves up one text row and the last row is cleared.
    private void PrintLine(string text)
    {
        Log.PrintLine(text);
        Array.Copy(_backgroundRows, 1, _backgroundRows, 0, _backgroundRows.Length - 1);
        _backgroundRows[^1] = -1;
    }
}
