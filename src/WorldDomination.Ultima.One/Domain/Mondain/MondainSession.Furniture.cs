using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    // 33f3(0, 24) draws the prompt marker at the start of every main-loop pass, before the poll.
    private readonly bool[] _promptMarks = [false, false, false, true];
    private int? _flashSound;

    /// <summary>
    /// Which rows of <see cref="Log" /> carry the ► prompt marker at column 0. The marker is drawn on the last row at
    /// the start of every main-loop pass; 3c7c scrolls column 0 with the text, so older markers climb the area.
    /// </summary>
    public IReadOnlyList<bool> LogMarks => _promptMarks;

    /// <summary>
    /// The sound routine id that plays while the screen is flashed (4031 ... 3ff9) by the last command, or null if
    /// it did not flash or the sound flag is off, when the flash ends before it can be seen.
    /// </summary>
    public int? FlashSound => _flashSound;

    /// <summary>The 16 colours the screen shows while flashed (4031).</summary>
    public int[] FlashPalette(VideoAdapter adapter) => MondainArena.FlashPalette(adapter);

    /// <summary>The 8×8 blink shape the cursor draws (4b3e) for a phase.</summary>
    public bool[] CursorShape(int phase) => MondainArena.CursorShape(phase);

    // 4031 flashes the palette, 053d plays the sound, 3ff9 restores the palette.
    private void Flash(int id)
    {
        Play(id);
        if (Read(SoundFlagOffset) != 0)
        {
            _flashSound = id;
        }
    }

    private void MarkPrompt() => _promptMarks[^1] = true;

    private void ScrollMarks()
    {
        Array.Copy(_promptMarks, 1, _promptMarks, 0, _promptMarks.Length - 1);
        _promptMarks[^1] = false;
    }

    /// <summary>
    /// Keeps what OUT left in the message area. MONDAIN clears none of rows 21-23 (the intro prints only at (1, 24)
    /// and 3ae2 erases only row 24), and 3c7c later scrolls the rows up with their text and column-0 markers, so
    /// OUT's last lines (for example the command that boarded the time machine) stay until they scroll away; 45a3 overwrites only the status columns.
    /// Row 24 is the line being typed: 3ae2 prints over it and erases it, so it starts empty here.
    /// </summary>
    public void InheritMessageArea(IReadOnlyList<string> outRows, IReadOnlyList<Out.OutCap> outCaps)
    {
        ArgumentNullException.ThrowIfNull(outRows);
        ArgumentNullException.ThrowIfNull(outCaps);
        for (int row = 0; row < _log.Length - 1; row++)
        {
            _log[row] = row < outRows.Count ? outRows[row] : string.Empty;
            _promptMarks[row] = outCaps.Any(cap => cap.Column == 0 && cap.Row == FirstMessageRow + row);
        }

        _log[^1] = string.Empty;
    }

    private const int FirstMessageRow = 21;
}
