using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Domain.FinalFight;

/// <summary>
/// The waits of the ending that the code states: <c>delay_loop</c> with byte offset <c>0xe</c> after each of the 64 redraws (<c>7308-730e</c>, <c>BB 0E 00 E8</c>) and with <c>6</c>
/// after each step of the endless scroll (the loop <c>73e1-7409</c>, <c>BB 06 00 E8</c>). Only the <c>delay_loop</c> part is modelled (the table word times
/// <see cref="BootTiming.DelayLoopInstructionsPerCount"/> instructions at <see cref="BootTiming.InstructionMicroseconds"/>, the cycles=500 rule); the stamping, the redraw and the
/// per-pass sound (<c>5ed7</c>) take time the port does not model, so the real pass is longer. At the start speed every table word is 0 and this part is 0.
/// </summary>
public static class EndingTiming
{
    /// <summary>The <c>delay_loop</c> byte offset after each stamping pass (<c>7308</c>).</summary>
    public const int PassDelayIndex = 0xe;

    /// <summary>The <c>delay_loop</c> byte offset after each scroll step (<c>73e1-7409</c>).</summary>
    public const int ScrollDelayIndex = 6;

    /// <summary>The <c>delay_loop</c> part of one stamping pass in microseconds at the current speed.</summary>
    public static double PassMicroseconds(GameSpeed speed) => DelayMicroseconds(speed, PassDelayIndex);

    /// <summary>The <c>delay_loop</c> part of one scroll step in microseconds at the current speed.</summary>
    public static double ScrollMicroseconds(GameSpeed speed) => DelayMicroseconds(speed, ScrollDelayIndex);

    private static double DelayMicroseconds(GameSpeed speed, int index)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return speed.DelayRounds(index) * BootTiming.DelayLoopInstructionsPerCount * BootTiming.InstructionMicroseconds;
    }
}
