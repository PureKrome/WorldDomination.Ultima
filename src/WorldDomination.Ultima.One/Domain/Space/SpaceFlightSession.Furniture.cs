namespace WorldDomination.Ultima.One.Domain.Space;

// The SPACE screen furniture that is not part of the flight view: the message area's prompt marker, the blinking
// cursor, the Shld/Fuel readouts and the Ztats frame-title caps.
public sealed partial class SpaceFlightSession
{
    private const int StatusLabelColumn = 31, ShieldRow = 21, FuelRow = 22, ExperienceRow = 23, CoinRow = 24, ValueColumn = 36;
    private int _cursorPhase, _cursorFrame = -1;

    /// <summary>Whether each of the four message rows starts with the ► prompt marker at column 0 (5662 at (0,24), scrolled with its row).</summary>
    public IReadOnlyList<bool> PromptMarkers => _session.Log.Markers;

    /// <summary>
    /// Gets the 8 × 8 cursor block (6ad8) as it was last drawn by the key reader (6a3f), or null when the last read
    /// found a key (the blank frame) or no read has happened. Each byte is one row, least significant bit leftmost.
    /// </summary>
    public SpaceCursorBlock? Cursor
    {
        get
        {
            if (_cursorFrame is < 0 or 4 || PendingReturn is not null)
            {
                return null;
            }

            // 5ae8 prints the Ztats prompt at column 1 and leaves the cursor after it; otherwise it follows the message text.
            int column = ShowingStats ? 1 + SpaceTexts.StatsPrompt.Length : _session.Log.CursorColumn;
            return new(column, 24, [.. SpaceData.CursorFrame(_cursorFrame)]);
        }
    }

    /// <summary>
    /// Gets the Shld and Fuel labels (3ade, DS:0f73 and 0f79) and readouts (06fb at (36,21), 0682 at (36,22)): low
    /// values (below 100) use the red role. The experience at (36,23) appears after the first kill (63ae), and the
    /// coins at (36,24) after the first paid docking (63f9); neither has a label or the red role.
    /// </summary>
    public IReadOnlyList<SpaceTextCell> StatusCells
    {
        get
        {
            // 0f25 -> 62d8, 6343: on the fatal path HP and food are printed over the same two slots before OUT is launched.
            var (shield, fuel) = _session.FatalReadout ?? new(SpaceReadout.Of(Shields), SpaceReadout.Of(Fuel));
            List<SpaceTextCell> cells =
            [
                new(StatusLabelColumn, ShieldRow, SpaceTexts.ShieldLabel, SpaceTextColor.Normal),
                new(StatusLabelColumn, FuelRow, SpaceTexts.FuelLabel, SpaceTextColor.Normal),
                new(ValueColumn, ShieldRow, shield.Text, Alert(shield)),
                new(ValueColumn, FuelRow, fuel.Text, Alert(fuel))
            ];
            if (_session.ExperienceShown)
            {
                cells.Add(new(ValueColumn, ExperienceRow, SpaceReadout.Of(Experience).Text, SpaceTextColor.Normal));
            }

            if (_session.CoinsShown)
            {
                cells.Add(new(ValueColumn, CoinRow, SpaceReadout.Of(_session.Coins).Text, SpaceTextColor.Normal));
            }

            return cells;
        }
    }

    /// <summary>Gets the frame-title caps on the Ztats screen (5662 and 5704), empty otherwise.</summary>
    public IReadOnlyList<SpaceGlyphCell> StatsGlyphs => _stats?.Glyphs ?? [];

    private static SpaceTextColor Alert(SpaceReadout readout) => readout.Low ? SpaceTextColor.Highlight : SpaceTextColor.Normal;

    // 6a3f: the cursor frame is drawn before the key is read; a key redraws the blank fifth frame and restarts at one.
    private byte ReadKey(Func<byte> readKey, bool prompt)
    {
        if (prompt)
        {
            _session.Log.MarkPrompt();
        }

        byte key = readKey();
        _cursorFrame = key != 0 ? 4 : _cursorPhase;
        _cursorPhase = key != 0 ? 1 : (_cursorPhase + 1) & 3;
        return key;
    }
}
