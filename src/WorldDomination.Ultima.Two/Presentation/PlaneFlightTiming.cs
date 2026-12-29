using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The length of one round of the plane's flight (<c>3a5f-3ad9</c>), from instruction counts at <c>cycles=500</c>, the rule of <see cref="CommandTiming"/>. An estimate, not
/// measured (docs/ultima2/exe/ULTIMAII-space.md, "The plane").
/// </summary>
public static class PlaneFlightTiming
{
    /// <summary>A round with no cell to draw: the map scan (200 cells of about 41, <c>5bc2-5c33</c>), the draw loop that skips them (<c>4aad</c>), the copy of the view (<c>5c76-5c86</c>) and the flight loop.</summary>
    public const int RoundInstructions = 11_500;

    /// <summary>One drawn cell (<c>4ac3-4acb</c>, <c>4a74-4aac</c>): 16 rows of 10 instructions and about 20 around them.</summary>
    public const int DrawnCellInstructions = 180;

    /// <summary>The <c>delay_loop</c> table byte offset of a round (<c>3a62</c>).</summary>
    public const int DelayOffset = 2;

    /// <summary>One round that drew <paramref name="drawnCells"/> cells (<see cref="PlaneFlight.DrawnCells"/>), with its engine sound <c>5ec7</c> and its <c>delay_loop</c>.</summary>
    public static double RoundMicroseconds(GameSpeed speed, bool soundOff, int drawnCells)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long sound = SpeakerRoutines.Sequence5ec7(SpeakerConditions.From(speed, soundOff)).TotalInstructions;
        long wait = BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(DelayOffset);
        return (RoundInstructions + (DrawnCellInstructions * (long)drawnCells) + sound + wait) * BootTiming.InstructionMicroseconds;
    }
}
