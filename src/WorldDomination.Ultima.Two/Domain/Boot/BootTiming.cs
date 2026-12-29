namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>
/// The wall-clock length of the intro and demo rounds, calibrated to the Steam DOSBox setting (<c>cycles=500</c> in <c>dosboxULTIMA2.conf</c>: 500,000
/// instructions per second, 2 µs each), the project-wide timing rule (docs/ultima2/bugs_and_differences.md, rows 5, D5 and D9). The counts are tallied by hand from
/// the listing, counting the game's own instructions only and an <c>INT</c> as one; the pace is therefore an approximation, recorded as difference D13.
/// </summary>
public static class BootTiming
{
    /// <summary>The time of one instruction at the reference speed.</summary>
    public const double InstructionMicroseconds = 2.0;

    /// <summary>
    /// The instructions of one <c>wait_or_escape</c> round (<c>0696-06aa</c>) with no key ready and an empty delay table: <c>MOV BX</c>, <c>CALL</c>, <c>delay_loop</c> with a zero count
    /// (<c>MOV</c>, <c>DEC</c>, <c>JS</c>, <c>RET</c> = 4), <c>CALL get_key</c> and its no-key path (<c>PUSH</c>, <c>MOV</c>, <c>INT 16h</c>, <c>MOV</c>, <c>JZ</c>, <c>CMP</c>, <c>JC</c>,
    /// <c>POP</c>, <c>RET</c> = 9), <c>CMP</c>, <c>JNZ</c>, <c>DEC DX</c>, <c>JNZ</c>.
    /// </summary>
    public const int WaitRoundBaseInstructions = 20;

    /// <summary>The instructions of one <c>delay_loop</c> round of its word count (<c>0715-071e</c>): <c>MOV AX</c>, 12 x (<c>DEC</c>, <c>JNZ</c>), <c>JMP</c>, <c>DEC BX</c>, <c>JS</c>.</summary>
    public const int DelayLoopInstructionsPerCount = 28;

    /// <summary>
    /// The instructions of one hold round (<c>0228-0235</c>) with an empty delay table: <c>MOV DI</c>, <c>0x2c00</c> x (<c>DEC</c>, <c>JNZ</c>), <c>MOV BX</c>, <c>CALL</c>,
    /// <c>delay_loop</c> with a zero count (4), <c>DEC SI</c>, <c>JNZ</c>.
    /// </summary>
    public const int HoldRoundBaseInstructions = 1 + (2 * BootScript.IntroHoldSpinCount) + 1 + 1 + 4 + 2;

    /// <summary>One <see cref="BootSession"/> wait round in microseconds at the current speed: the base plus the delay table word for index <see cref="BootScript.WaitDelayIndex"/>.</summary>
    public static double WaitRoundMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return (WaitRoundBaseInstructions + (DelayLoopInstructionsPerCount * speed.DelayRounds(BootScript.WaitDelayIndex))) * InstructionMicroseconds;
    }

    /// <summary>One intro hold round in microseconds at the current speed (delay index <see cref="BootScript.IntroHoldDelayIndex"/>).</summary>
    public static double HoldRoundMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return (HoldRoundBaseInstructions + (DelayLoopInstructionsPerCount * speed.DelayRounds(BootScript.IntroHoldDelayIndex))) * InstructionMicroseconds;
    }
}
