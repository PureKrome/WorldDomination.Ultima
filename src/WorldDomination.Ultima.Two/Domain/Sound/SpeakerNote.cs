namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// One stretch of the speaker output: a tone of one PIT divisor, or silence. <see cref="Instructions"/> is the time in instructions of the original; the other values follow from it.
/// </summary>
/// <param name="Audible">True when the speaker gate is on; false for the silence of a rest.</param>
/// <param name="Divisor">The PIT channel 2 divisor (0 means 65,536); always 0 for silence.</param>
/// <param name="Instructions">The instructions the original executes while this note sounds.</param>
public readonly record struct SpeakerNote(bool Audible, ushort Divisor, long Instructions)
{
    /// <summary>The frequency in hertz; 0 for silence.</summary>
    public double Frequency => Audible ? SpeakerTiming.Frequency(Divisor) : 0;

    /// <summary>The length at the <c>cycles=500</c> reference speed.</summary>
    public double Microseconds => Instructions * SpeakerTiming.InstructionMicroseconds;
}
