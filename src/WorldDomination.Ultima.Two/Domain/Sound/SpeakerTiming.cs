using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The constants of the PC-speaker model. The routines time their tones by busy loops, so a tone's length is an instruction count; the count becomes time with the project-wide
/// <c>cycles=500</c> rule (500,000 instructions per second, 2 µs each, decision U2-01, <see cref="BootTiming.InstructionMicroseconds"/>). Evidence: docs/ultima2/exe/ULTIMAII-boot.md, "Sound path".
/// </summary>
public static class SpeakerTiming
{
    /// <summary>The input clock of the PIT in hertz. The speaker frequency is this divided by the divisor (arithmetic, not measured; boot notes).</summary>
    public const double PitInputHertz = 1_193_182.0;

    /// <summary>The time of one instruction at the reference speed.</summary>
    public const double InstructionMicroseconds = BootTiming.InstructionMicroseconds;

    /// <summary>The delay table byte offset of <c>[58c]</c> (<c>0x580 + 0xc</c>): the word every tone length loop reads (<c>5cda</c>, <c>5d40</c>).</summary>
    public const int SpinDelayIndex = 0xc;

    /// <summary>The divisor that stands for 65,536 in the PIT: a programmed 0 counts a full 16-bit turn.</summary>
    public const int FullTurnDivisor = 0x10000;

    /// <summary>
    /// The number of passes of the inner loop <c>MOV AX,[58c]</c> / <c>DEC AX</c> / <c>JNS</c> (<c>5cda-5cde</c>) for a table word. The loop ends when the decremented value has its
    /// sign bit set: a word below 0x8000 takes <c>word + 1</c> passes, 0x8000 takes 0x8001 and any other word 1.
    /// </summary>
    public static int InnerPasses(ushort delayWord) => delayWord switch
    {
        < 0x8000 => delayWord + 1,
        0x8000 => 0x8001,
        _ => 1,
    };

    /// <summary>The instructions of one outer pass of the length loop (<c>5cda-5ce1</c>): <c>MOV AX</c>, 2 per inner pass, <c>DEC CX</c>, <c>JNZ</c>.</summary>
    public static long InstructionsPerCount(ushort delayWord) => 3 + (2L * InnerPasses(delayWord));

    /// <summary>The instructions of a length loop of <paramref name="count"/> passes; a count of 0 wraps and runs 65,536 passes (<c>DEC CX</c> before <c>JNZ</c>).</summary>
    public static long SpinInstructions(ushort count, ushort delayWord) =>
        (count == 0 ? 0x10000L : count) * InstructionsPerCount(delayWord);

    /// <summary>The frequency of a PIT divisor in hertz (a divisor of 0 is 65,536).</summary>
    public static double Frequency(ushort divisor) => PitInputHertz / (divisor == 0 ? FullTurnDivisor : divisor);
}
