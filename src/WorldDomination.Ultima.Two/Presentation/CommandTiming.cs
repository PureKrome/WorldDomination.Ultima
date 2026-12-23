using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The waits of the command loop, from instruction counts at <c>cycles=500</c> (2 µs each), the rule <see cref="BootTiming"/> uses. They are estimates: <c>INT</c> counts as one
/// instruction and drawing of changed cells is not counted (docs/exe/ULTIMAII-textwindow.md, "Waits").
/// </summary>
public static class CommandTiming
{
    /// <summary>One empty poll of the main loop (<c>08c8-08da</c>) with an empty delay table: the same 20 instructions as a boot wait round.</summary>
    public const int IdlePollInstructions = 20;

    /// <summary>The polls before <c>[21]</c> wraps (<c>08d6</c>).</summary>
    public const int PollsPerPass = 0x100;

    /// <summary>The passes before <c>[22]</c>, which starts at <c>0xc0</c>, wraps (<c>089b</c>, <c>08f9</c>).</summary>
    public const int IdlePasses = 0x40;

    /// <summary>The map scan and tile rotation between passes (<c>5ab1</c>, <c>4aad</c>, eight tile rotations), with no changed cell to draw.</summary>
    public const int MapPassInstructions = 11_000;

    /// <summary>One empty poll of the direction read (<c>2370-2387</c>): <c>get_key</c> and its test, five <c>NOP</c>, the counter.</summary>
    public const int DirectionPollInstructions = 19;

    /// <summary>The polls before the direction read gives up: the 16-bit counter <c>[1f]</c>/<c>[20]</c>.</summary>
    public const int DirectionPolls = 0x10000;

    /// <summary>The <c>Z</c> characters a sleeping turn prints (<c>08a7</c>).</summary>
    public const int SleepLength = 0x14;

    /// <summary>The instructions of the wait after each <c>Z</c> (<c>08b1-08bd</c>): 255 passes of <c>DEC</c>, five <c>NOP</c>, <c>JNZ</c>.</summary>
    public const int SleepWaitInstructions = 255 * 7;

    /// <summary>The instructions of each of the three rounds after a TLK line (<c>4214-4218</c>): a 0xffff count of <c>DEC</c>, <c>JNZ</c>.</summary>
    public const int TalkPauseInstructions = 0xffff * 2;

    /// <summary>The rounds after a TLK line (<c>4211</c>).</summary>
    public const int TalkPauseRounds = 3;

    /// <summary>One star pass without its waits (<c>6b3e-6c75</c>): 64 stars of about 125 instructions.</summary>
    public const int StarPassInstructions = 64 * 125;

    /// <summary>The end-of-pass wait per unit of <c>[4c7]</c> (<c>6c82-6c89</c>): 16 times <c>DEC</c>, <c>JNZ</c>.</summary>
    public const int StarPassInstructionsPerMode = 16 * 2;

    /// <summary>The time with no key after which the command loop prints <c>PASS</c> (<c>08ff-0933</c>), in microseconds.</summary>
    public static double IdlePassMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long poll = IdlePollInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0));
        return IdlePasses * ((PollsPerPass * poll) + MapPassInstructions) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The time a direction read waits before it gives up (<c>2389-2392</c>), in microseconds.</summary>
    public static double DirectionMicroseconds => (double)DirectionPollInstructions * DirectionPolls * BootTiming.InstructionMicroseconds;

    /// <summary>The pause after a TLK line (<c>4211-4221</c>), each round also a <c>delay_loop</c> at byte offset 4, in microseconds.</summary>
    public static double TalkPauseMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long round = TalkPauseInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(4));
        return TalkPauseRounds * round * BootTiming.InstructionMicroseconds;
    }

    /// <summary>One star pass in pass mode <paramref name="mode"/>; an idle pass (0x80) also has the <c>delay_loop</c> at byte offset 0x14 before the key poll (<c>6a89</c>).</summary>
    public static double StarPassMicroseconds(GameSpeed speed, int mode)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long wait = mode >= 0x80 ? BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0x14) : 0;
        return (StarPassInstructions + (StarPassInstructionsPerMode * (long)mode) + wait) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>One step of the touchdown walk (<c>3994-39bd</c>): the map draw and the <c>delay_loop</c> at byte offset 0x1c.</summary>
    public static double LandingStepMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return (MapPassInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0x1c))) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The length of a sleeping turn, in microseconds.</summary>
    public static double SleepMicroseconds => (double)SleepLength * SleepWaitInstructions * BootTiming.InstructionMicroseconds;
}
