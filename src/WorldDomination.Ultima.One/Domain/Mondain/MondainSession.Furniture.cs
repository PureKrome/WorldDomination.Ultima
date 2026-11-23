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
}
