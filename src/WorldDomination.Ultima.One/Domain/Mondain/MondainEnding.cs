namespace WorldDomination.Ultima.One.Domain.Mondain;

public enum MondainEndingPhase
{
    /// <summary>The collapsed boss and the "THOU ART VICTORIOUS!" box (1ea8).</summary>
    Prelude,

    /// <summary>The cleared screen with the ending image (1f31).</summary>
    Image,

    /// <summary>The image with the restart line; the DOS program waits here forever.</summary>
    Restart
}

/// <summary>The victory sequence 1f31 runs. It never returns to OUT and writes nothing.</summary>
public sealed class MondainEnding
{
    /// <summary>1ea8 waits 10 BIOS ticks, then flushes the keyboard before it reads a key.</summary>
    public const int PreludeDelayTicks = 10;

    /// <summary>1f31 waits 75 BIOS ticks (0x4b) after drawing the image.</summary>
    public const int ImageHoldTicks = 75;

    internal MondainEnding(MondainArena arena)
    {
        Dialog = arena.VictoryDialog();
        RestartText = arena.RestartText;
    }

    public MondainEndingPhase Phase { get; private set; }
    public MondainDialog Dialog { get; }

    /// <summary>Printed at (4, 24) once the image has been held.</summary>
    public string RestartText { get; }

    /// <summary>Any key after the delay ends the prelude (1ea8 polls 4aa5 until a key arrives).</summary>
    public bool Press(long ticksInPhase)
    {
        if (Phase != MondainEndingPhase.Prelude || ticksInPhase < PreludeDelayTicks)
        {
            return false;
        }

        Phase = MondainEndingPhase.Image;
        return true;
    }

    /// <summary>Moves from the image to the restart line after the 75-tick hold.</summary>
    public void Advance(long ticksInPhase)
    {
        if (Phase == MondainEndingPhase.Image && ticksInPhase >= ImageHoldTicks)
        {
            Phase = MondainEndingPhase.Restart;
        }
    }
}
