namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>
/// Timing of the two hyperjump star passes (SPACE 2003, the loops at 213f and 2164). DOS runs them with no retrace wait, so their pace is
/// pure CPU time. The port calibrates it to the Steam release's DOSBox <c>cycles=500</c> (500,000 instructions per
/// second), the same reference the sound routines use (<c>OutSounds.LoopSeconds</c>, U1-13). The instruction counts
/// are tallied from the 16-bit listing on the CGA/Tandy <c>put_pixel</c> path; see docs/ultima1/exe/SPACE.EXE.md.
/// </summary>
internal static class SpaceWarp
{
    /// <summary>Steps of the first pass (201, no erase), which leave a trail behind every star.</summary>
    internal const int TrailSteps = 201;

    /// <summary>Steps of the second pass (200, reseeded), which erase the trails again.</summary>
    internal const int EraseSteps = 200;

    private const double InstructionsPerSecond = 500_000;
    private const int Stars = 40;

    // Per star, normal path: 17 (quotients) + 2 + 2 (mode checks) + 35 (move and in_viewport) + 54 (draw: 11 + put_pixel 42 + 1)
    // + 11 (save old position) = 121. Pass 2 also erases the old pixel: replaces the 2-instruction skip with 80
    // (6 + in_viewport 18 + 3 + 8 + put_pixel 42 + 1), giving 199.
    private const int TrailStarInstructions = 121;
    private const int EraseStarInstructions = 199;

    // draw_crosshair(0) is two draw_line calls of five pixels; an estimate (about 5 x 55 per line), not an exact count.
    private const int CrosshairEraseInstructions = 600;

    // Prologue and epilogue, loop control and two play_sound calls with the sound flag off.
    private const int StepFixedInstructions = 40;

    /// <summary>Gets the time one first-pass step takes (5,480 instructions, 10.96 ms).</summary>
    internal static TimeSpan TrailStep { get; } = Duration(Stars * TrailStarInstructions);

    /// <summary>Gets the time one second-pass step takes (8,600 instructions, 17.2 ms).</summary>
    internal static TimeSpan EraseStep { get; } = Duration(Stars * EraseStarInstructions);

    /// <summary>Gets the time both passes take together.</summary>
    internal static TimeSpan Total { get; } = TrailStep * TrailSteps + EraseStep * EraseSteps;

    private static TimeSpan Duration(int starInstructions) => TimeSpan.FromSeconds(
        (starInstructions + CrosshairEraseInstructions + StepFixedInstructions) / InstructionsPerSecond);
}
