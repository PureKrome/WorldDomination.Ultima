namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>The lift-off countdown that SPACE runs once at startup (3a4e) before its first shield check.</summary>
public sealed class SpaceLiftOff
{
    /// <summary>BIOS timer callbacks the countdown waits after each step that saw no key (3a4e: <c>5b6d(0x12)</c>).</summary>
    public const int TicksPerStep = 18;
    private const int Start = 10;
    private int _number = Start;
    private readonly SpaceAssets _assets;
    private bool _closing;

    /// <summary>Gets the text log, four rows, oldest first; the countdown prints on the last row.</summary>
    public IReadOnlyList<string> Lines => Log.Lines;

    /// <summary>Gets whether the lift-off line has been printed and flight may start.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>Gets the BIOS timer callbacks to wait before the next <see cref="Step"/>.</summary>
    public int WaitTicks { get; private set; }

    internal SpaceMessageLog Log { get; } = new();

    /// <summary>Starts the countdown with the texts read from the executable.</summary>
    public SpaceLiftOff(SpaceAssets assets)
    {
        ArgumentNullException.ThrowIfNull(assets);
        _assets = assets;
    }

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
            Log.PrintLine(_assets.Text(SpaceTexts.EndLine));
            Log.PrintLine(_assets.Text(SpaceTexts.LiftedOff));
            IsComplete = true;
            return;
        }

        Log.Print(_number);
        if (_number != 1)
        {
            Log.Print(_assets.Text(SpaceTexts.CountdownDots));
        }

        // The key is read once per step and is never dispatched as a command.
        bool keyPressed = readKey() != 0;
        WaitTicks = keyPressed ? 0 : TicksPerStep;
        _number--;
        _closing = _number == 0 || keyPressed;
    }
}
