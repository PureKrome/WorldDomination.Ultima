using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Domain.Idle;

/// <summary>
/// The length of the idle loop's parts from instruction counts at <c>cycles=500</c>, the rule of <see cref="BootTiming"/> (an <c>INT</c> counts as one). The tally is in
/// docs/ultima2/exe/ULTIMAII-idle.md, with two measurements from recordings of the original, which are about 5 % longer.
/// </summary>
public static class IdleTiming
{
    /// <summary>One empty poll (<c>08c8-08da</c>) with an empty delay table.</summary>
    public const int PollInstructions = 20;

    /// <summary>The polls before <c>[21]</c>, which starts at 0, wraps (<c>08d6</c>).</summary>
    public const int PollsPerPass = 0x100;

    /// <summary>The passes before <c>[22]</c>, which starts at <c>0xc0</c>, wraps (<c>089b</c>, <c>08f9</c>).</summary>
    public const int PassesPerIdle = 0x40;

    /// <summary>The redraw and rotation of one pass (<c>08dc-08fd</c>, <c>5ab1</c>, <c>4aad</c>, five times <c>4afc</c>) without its drawn cells, on the world map.</summary>
    public const int RedrawInstructions = 12_071;

    /// <summary>What one drawn cell adds (<c>4ac3-4acb</c> and <c>4a74</c>, less the skip bit it does not set).</summary>
    public const int DrawnCellInstructions = 183;

    /// <summary>The 256 polls of one pass, each with a <c>delay_loop</c> at byte offset 0, in microseconds.</summary>
    public static double PollMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long poll = PollInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0));
        return PollsPerPass * poll * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The redraw and rotation that end a pass, in microseconds.</summary>
    /// <param name="drawnCells">The cells drawn: at least the player's own, and all water and force field.</param>
    public static double RedrawMicroseconds(int drawnCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(drawnCells);
        return (RedrawInstructions + (DrawnCellInstructions * drawnCells)) * BootTiming.InstructionMicroseconds;
    }
}
