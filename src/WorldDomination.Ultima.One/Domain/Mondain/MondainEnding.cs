using WorldDomination.Ultima.One.Domain.Out.Sound;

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

    /// <summary>
    /// 1ea8 polls the keyboard with no delay (4aa5 with a zero colour) until a key arrives or the counter DS:[BP+2],
    /// left at 3 by the sound loop, passes 10,000: 9,998 empty polls, after which 1f31 goes on without a key.
    /// </summary>
    public const int PreludePollLimit = 9998;

    /// <summary>The single pixel 1ea8 plots (39c5) at (50, 7) in the bright colour (DS:2040) before the box.</summary>
    public const int PixelX = 50, PixelY = 7;

    /// <summary>
    /// Instructions per empty poll: 42 in 4aa5 with a zero colour (24 from 4aa5 to the CALL of 4b3e, 3 in 4b3e which
    /// returns at once, 15 from 4ad5 to the RET at 4b3b via 4b0e, 4b10 and 4b24) plus 10 in the 1ea8 loop
    /// (1f15-1f2a), 52 in all.
    /// </summary>
    public const int PollInstructions = 52;

    /// <summary>
    /// 2 µs per instruction, the Steam DOSBox reference speed (cycles=500) also used for the sound pitch
    /// (docs/ultima1/bugs_and_differences.md row 5), so one poll takes 104 µs.
    /// </summary>
    public const int PollMicroseconds = PollInstructions * 2;

    /// <summary>A BIOS timer tick (65,536 PIT counts at 1,193,182 Hz) in microseconds.</summary>
    public const double TickMicroseconds = 65536.0 * 1_000_000 / 1_193_182;

    /// <summary>1ea8 forces the sound flag on (1ed0) and calls play_sound(5) three times (1ef0-1f07) after the box.</summary>
    public const int PreludeSound = 5, PreludeSoundCount = 3;

    /// <summary>
    /// Ticks the three sound-5 calls hold the box before the delay: each speaker routine blocks for its whole pulse
    /// list (about 1.204 s at the reference speed, so about 65.8 ticks for the three).
    /// </summary>
    public static readonly double PreludeSoundTicks = PreludeSoundCount
        * OutSounds.Pulses(PreludeSound).Sum(pulse => (double)pulse.Loops) * OutSounds.LoopSeconds
        * 1_000_000 / TickMicroseconds;

    /// <summary>The first whole tick at which 1ea8 reads a key: after the three sounds and the 10-tick delay.</summary>
    public static readonly long PreludeKeyTick = (long)Math.Ceiling(PreludeSoundTicks + PreludeDelayTicks);

    /// <summary>The first whole tick at which the sounds, the delay and 9,998 polls (about 1.04 s, 18.9 ticks) are over.</summary>
    public static readonly long PreludeEndTick = (long)Math.Ceiling(
        PreludeSoundTicks + PreludeDelayTicks + PreludePollLimit * (double)PollMicroseconds / TickMicroseconds);

    internal MondainEnding()
    {
        Dialog = MondainArena.VictoryDialog();
        RestartText = MondainArena.RestartText;
    }

    public MondainEndingPhase Phase { get; private set; }
    public MondainDialog Dialog { get; }

    /// <summary>Printed at (4, 24) once the image has been held.</summary>
    public string RestartText { get; }

    /// <summary>
    /// Any key after the sounds and the delay ends the prelude (1ea8 flushes the keyboard at 1f12, then polls 4aa5 until a
    /// key arrives); earlier keys are flushed.
    /// </summary>
    public bool Press(long ticksInPhase)
    {
        if (Phase != MondainEndingPhase.Prelude || ticksInPhase < PreludeKeyTick)
        {
            return false;
        }

        Phase = MondainEndingPhase.Image;
        return true;
    }

    /// <summary>
    /// Ends the prelude once the 10-tick delay and the busy poll window have both passed with no key (1ea8 loop at
    /// 1f15). Returns true when the prelude ended.
    /// </summary>
    public bool Expire(long ticksInPhase)
    {
        if (Phase != MondainEndingPhase.Prelude || ticksInPhase < PreludeEndTick)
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
