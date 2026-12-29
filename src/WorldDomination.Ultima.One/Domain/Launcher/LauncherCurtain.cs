namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// Timing of the title curtain (ULTIMA 1000:0926 curtain_reveal_logo). DOS clears pixel rows 20-83 with one
/// fill_rect and then plots the logo one column at a time, the top row i and the bottom row 63-i together, with no
/// wait, so its pace is pure CPU time. The port calibrates it to the Steam release's DOSBox <c>cycles=500</c>
/// (500,000 instructions per second, 2 microseconds each), the same reference as <c>SpaceWarp</c> and
/// <c>OutSounds.LoopSeconds</c> (U1-13). Counts come from the 16-bit listing on the CGA/Tandy <c>put_pixel</c> path;
/// see docs/ultima1/exe/ULTIMA.EXE.md. The result is an approximation (docs/ultima1/bugs_and_differences.md, D9).
/// </summary>
internal static class LauncherCurtain
{
    /// <summary>Gets the first pixel row cleared (and the first logo row), <c>fill_rect(0, 0x14, 0x13f, 0x53, 0)</c>.</summary>
    internal const int FirstRow = 20;

    /// <summary>Gets the number of pixel rows cleared and drawn (rows 20-83).</summary>
    internal const int Rows = LauncherAssets.LogoRows;

    /// <summary>Gets the number of row pairs (top row i with bottom row 63-i).</summary>
    internal const int Pairs = Rows / 2;

    /// <summary>Gets the number of logo columns per row.</summary>
    internal const int Columns = LauncherAssets.LogoColumns;

    /// <summary>Gets the number of steps: one per column of each row pair, top pixel then bottom pixel.</summary>
    internal const int Steps = Pairs * Columns;

    // The split between the two logo tables: columns below 198 use 3262, the rest 4320 (see LauncherAssets.LogoPixel).
    private const int LeftColumns = 198;

    // Per column, 0973-0a13: first pixel test 12 (left table) or 14 (right), second test 13 or 15, loop tail 6 with its jmp.
    private const int LeftColumnInstructions = 12 + 13 + 6;
    private const int RightColumnInstructions = 14 + 15 + 6;

    // A lit pixel: three pushes, the call, put_pixel on the CGA path (13 to 38f5-3913, 2 mode tests, 19 body, 8 epilogue = 42), mov sp.
    private const int LitPixelInstructions = 3 + 1 + 42 + 1;

    // Per row pair: 0960-096e loop head 4; the last column's tail runs 0a16-0a1f (jge taken, no jmp) instead of the jmp, 3 more.
    private const int PairHeadInstructions = 4;
    private const int PairTailInstructions = 3;

    // The fill: 0926-095b about 28 (the call included), fill_rect setup about 50, epilogue 6, per row 21 instructions plus 80 rep stosb
    // iterations (320 pixels at 4 per byte). The rep iterations are counted as one instruction each, an estimate.
    private const int ClearSetupInstructions = 28 + 50 + 6;
    private const int ClearRowInstructions = 21 + 80;

    // 2 microseconds is exactly 20 ticks of 100 ns, so the budget arithmetic is integral and split-time safe.
    private const long TicksPerInstruction = TimeSpan.TicksPerSecond / 500_000; // 500,000 instructions per second.

    private static readonly TimeSpan[] StepDurations = BuildStepDurations();

    /// <summary>Gets the time the fill of rows 20-83 takes before the first column is plotted.</summary>
    internal static TimeSpan ClearDuration { get; } = FromInstructions(ClearSetupInstructions + Rows * ClearRowInstructions);

    /// <summary>Gets the time every step takes together, after the clear.</summary>
    internal static TimeSpan RevealDuration { get; } = SumSteps();

    /// <summary>Gets the time the step at <paramref name="step" /> takes.</summary>
    internal static TimeSpan StepDuration(int step) => StepDurations[step];

    /// <summary>Gets the instructions DOS spends on a step: the loop overhead plus 47 for each lit pixel.</summary>
    internal static int StepInstructions(int step)
    {
        var (pair, column) = Math.DivRem(step, Columns);
        int instructions = column < LeftColumns ? LeftColumnInstructions : RightColumnInstructions;
        if (LauncherAssets.LogoPixel(pair, column, fizzle: false))
        {
            instructions += LitPixelInstructions;
        }

        if (LauncherAssets.LogoPixel(Rows - 1 - pair, column, fizzle: false))
        {
            instructions += LitPixelInstructions;
        }

        if (column == 0)
        {
            instructions += PairHeadInstructions;
        }
        else if (column == Columns - 1)
        {
            instructions += PairTailInstructions;
        }

        return instructions;
    }

    private static TimeSpan FromInstructions(long instructions) => TimeSpan.FromTicks(instructions * TicksPerInstruction);

    private static TimeSpan[] BuildStepDurations()
    {
        var durations = new TimeSpan[Steps];
        for (int step = 0; step < Steps; step++)
        {
            durations[step] = FromInstructions(StepInstructions(step));
        }

        return durations;
    }

    private static TimeSpan SumSteps()
    {
        long ticks = 0;
        foreach (var duration in StepDurations)
        {
            ticks += duration.Ticks;
        }

        return TimeSpan.FromTicks(ticks);
    }
}
