using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Space;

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

    /// <summary>The empty polls in one step of <c>[20]</c>, the high byte of that counter.</summary>
    public const int PollsPerHighByte = 0x100;

    /// <summary><c>[20]</c> after a direction read that waited this long (less than <see cref="DirectionMicroseconds"/>).</summary>
    public static byte DirectionPollCountHigh(double waitedMicroseconds) =>
        (byte)(waitedMicroseconds / (DirectionPollInstructions * BootTiming.InstructionMicroseconds) / PollsPerHighByte);

    /// <summary>
    /// One empty poll of the tower and dungeon loop (<c>2807-2822</c>): an empty <c>delay_loop</c>, <c>get_key</c>, its test, six <c>PUSH</c> and <c>POP</c> pairs and the counter.
    /// </summary>
    public const int DungeonPollInstructions = 32;

    /// <summary>The polls before the dungeon loop prints <c>PASS</c>: <c>DI</c> starts at <c>0xff</c> and <c>SI</c> at 2 (<c>27fb-2825</c>).</summary>
    public const int DungeonPolls = 0xff + 0x10000;

    /// <summary>The instructions of the wait after each <c>Z</c> of a dungeon sleeping turn (<c>27db-27e2</c>): 255 passes of <c>DEC</c>, <c>JNZ</c>.</summary>
    public const int DungeonSleepWaitInstructions = 255 * 2;

    /// <summary>The <c>Z</c> characters a sleeping turn prints (<c>08a7</c>).</summary>
    public const int SleepLength = 0x14;

    /// <summary>The instructions of the wait after each <c>Z</c> (<c>08b1-08bd</c>): 255 passes of <c>DEC</c>, five <c>NOP</c>, <c>JNZ</c>.</summary>
    public const int SleepWaitInstructions = 255 * 7;

    /// <summary>The instructions of each of the three rounds after a TLK line (<c>4214-4218</c>): a 0xffff count of <c>DEC</c>, <c>JNZ</c>.</summary>
    public const int TalkPauseInstructions = 0xffff * 2;

    /// <summary>The rounds after a TLK line (<c>4211</c>).</summary>
    public const int TalkPauseRounds = 3;

    /// <summary>The <c>delay_loop</c> table byte offset of each of those rounds (<c>421a</c>).</summary>
    public const int TalkPauseDelayOffset = 4;

    /// <summary>One star pass without its waits (<c>6b3e-6c75</c>): 64 stars of about 125 instructions.</summary>
    public const int StarPassInstructions = 64 * 125;

    /// <summary>The end-of-pass wait per unit of <c>[4c7]</c> (<c>6c82-6c89</c>): 16 times <c>DEC</c>, <c>JNZ</c>.</summary>
    public const int StarPassInstructionsPerMode = 16 * 2;

    /// <summary>The <c>delay_loop</c> table byte offsets of the flight's loops (<c>6e36</c>, <c>6e5c</c>; <c>6e76</c>; <c>6f51</c>, <c>6f6d</c>; <c>6a89</c>, <c>6f82</c>) and of the touchdown walk (<c>39b1</c>).</summary>
    public const int EngageDelayOffset = 0x16;

    /// <summary>After each pass of modes 2 to 0x7e.</summary>
    public const int AccelerateDelayOffset = 0x18;

    /// <summary>After each pass of a hyperwarp.</summary>
    public const int WarpDelayOffset = 0x1a;

    /// <summary>Before each key poll in flight.</summary>
    public const int FlightWaitDelayOffset = 0x14;

    /// <summary>After each step of the touchdown walk.</summary>
    public const int LandingDelayOffset = 0x1c;

    /// <summary>The time with no key after which the command loop prints <c>PASS</c> (<c>08ff-0933</c>), in microseconds.</summary>
    public static double IdlePassMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long poll = IdlePollInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0));
        return IdlePasses * ((PollsPerPass * poll) + MapPassInstructions) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The time with no key after which the tower and dungeon loop prints <c>PASS</c>, in microseconds.</summary>
    public static double DungeonIdlePassMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long poll = DungeonPollInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(0));
        return DungeonPolls * poll * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The length of a dungeon sleeping turn, in microseconds.</summary>
    public static double DungeonSleepMicroseconds => (double)SleepLength * DungeonSleepWaitInstructions * BootTiming.InstructionMicroseconds;

    /// <summary>The time a direction read waits before it gives up (<c>2389-2392</c>), in microseconds.</summary>
    public static double DirectionMicroseconds => (double)DirectionPollInstructions * DirectionPolls * BootTiming.InstructionMicroseconds;

    /// <summary>The pause after a TLK line (<c>4211-4221</c>), each round also a <c>delay_loop</c> at byte offset 4, in microseconds.</summary>
    public static double TalkPauseMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        long round = TalkPauseInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(TalkPauseDelayOffset));
        return TalkPauseRounds * round * BootTiming.InstructionMicroseconds;
    }

    /// <summary>One star pass in pass mode <paramref name="mode"/> and the <c>delay_loop</c> its loop runs after it.</summary>
    public static double StarPassMicroseconds(GameSpeed speed, FlightLoop loop, int mode)
    {
        ArgumentNullException.ThrowIfNull(speed);
        int offset = loop switch
        {
            FlightLoop.Engage => EngageDelayOffset,
            FlightLoop.Accelerate => AccelerateDelayOffset,
            FlightLoop.Warp => WarpDelayOffset,
            _ => FlightWaitDelayOffset
        };
        long wait = BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(offset);
        return (StarPassInstructions + (StarPassInstructionsPerMode * (long)mode) + wait) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>One step of the touchdown walk (<c>3994-39bd</c>): the map draw and the <c>delay_loop</c> at byte offset 0x1c.</summary>
    public static double LandingStepMicroseconds(GameSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return (MapPassInstructions + (BootTiming.DelayLoopInstructionsPerCount * (long)speed.DelayRounds(LandingDelayOffset))) * BootTiming.InstructionMicroseconds;
    }

    /// <summary>The length of a sleeping turn, in microseconds.</summary>
    public static double SleepMicroseconds => (double)SleepLength * SleepWaitInstructions * BootTiming.InstructionMicroseconds;
}
