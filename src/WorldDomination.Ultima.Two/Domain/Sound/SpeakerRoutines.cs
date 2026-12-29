using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The PC-speaker routines of <c>ULTIMAII.EXE</c> (<c>5c95-5fe0</c>) as pure functions: each returns the <see cref="SpeakerTimeline"/> the original produces for the same inputs.
/// The routines program the PIT directly (<c>OUT 43h</c>, <c>42h</c>) and gate the speaker with port <c>61h</c>; they busy-wait for each tone, so every length is counted in
/// instructions (<see cref="SpeakerTiming"/>). The calls in each method mirror the listing, and the numbers in the comments are the instructions of the listed block, so a
/// reviewer can check them against <c>docs/ultima2/exe/ULTIMAII-sound.md</c>. Nothing here plays anything: see <see cref="ISpeakerSink"/>.
/// </summary>
public static class SpeakerRoutines
{
    /// <summary>The number of sound sequences in the table at <c>CS:5d9b</c>.</summary>
    public const int SequenceCount = 3;

    // CS:5d5d-5d68, three records of notes (duration byte, divisor word), each ended by a zero duration (docs/ultima2/exe/ULTIMAII-data.md). 0xffff is a rest.
    private static readonly (byte Duration, ushort Divisor)[][] Sequences =
    [
        [(5, 0x4000)],
        [(1, 0x0100)],
        [(1, 0x0100)],
    ];

    // The set-up of each wrapper before CALL 5da9 and its clean-up after: pushes, five MOVs, the CALL, the pops and the RET. 5e3b, 5eac, 5ed7 and 5ef2 save four registers,
    // 5fa6, 5fc3 and 5fe0 save five.
    private const int FourRegisterEntry = 10;
    private const int FourRegisterExit = 5;
    private const int FiveRegisterEntry = 11;
    private const int FiveRegisterExit = 6;

    // 255 passes of the wait after a footstep (255a-2572, 2578-258e): per pass MOV BH, MOV BL, MOV SI, 32 x (DEC SI, JNZ), MOV BX, CALL, delay_loop(0x10), DEC DI, JNZ.
    private const int FootstepWaitPasses = 0xff;
    private const int FootstepWaitPrelude = 3;
    private const int FootstepWaitPassBase = 71;
    private const int FootstepWaitDelayIndex = 0x10;

    // 2593-2599: MOV BX, CALL and delay_loop(0x12).
    private const int FootstepTailBase = 2;
    private const int FootstepTailDelayIndex = 0x12;

    // delay_loop (0711): MOV BX,[BX+580], then per round 28 instructions, then DEC BX, JS and RET.
    private const int DelayLoopBase = 4;

    /// <summary>
    /// The walking sounds of one step (<c>2557-2599</c>): <c>5ec7</c>, a wait, <c>5ec7</c> and a short <c>delay_loop</c>. A horse (<paramref name="horse"/>) plays <c>5ec7</c> and the wait once
    /// more first (<c>2557-2572</c>), then the walk (<c>264e</c> calls <c>2575</c>). Empty when the sound is off. <paramref name="steady"/> (U2-H8, #301) times the tones and the waits as at the fastest speed.
    /// </summary>
    public static SpeakerTimeline Footsteps(GameSpeed speed, bool soundOff, bool horse, bool steady = false)
    {
        ArgumentNullException.ThrowIfNull(speed);
        SpeakerConditions conditions = SpeakerConditions.From(speed, soundOff, steady);
        if (soundOff)
        {
            return Sequence5ec7(conditions);
        }

        long wait = FootstepWaitPrelude + (FootstepWaitPasses * (long)(FootstepWaitPassBase + DelayLoop(speed, FootstepWaitDelayIndex, steady)));
        long tail = FootstepTailBase + DelayLoop(speed, FootstepTailDelayIndex, steady);
        SpeakerTimeline step = Sequence5ec7(conditions);
        var parts = new List<(SpeakerTimeline Sound, long Silence)> { (step, wait), (step, tail) };
        if (horse)
        {
            parts.Insert(0, (step, wait));
        }

        var notes = new List<SpeakerNote>();
        long total = 0;
        foreach (var (sound, silence) in parts)
        {
            notes.AddRange(sound.Notes);
            notes.Add(new SpeakerNote(false, 0, silence));
            total += sound.TotalInstructions + silence;
        }

        return new SpeakerTimeline(notes, total);
    }

    private static int DelayLoop(GameSpeed speed, int index, bool steady) => DelayLoopBase + (steady ? 0 : BootTiming.DelayLoopInstructionsPerCount * speed.DelayRounds(index));

    /// <summary>Plays one of the named sounds with the given flag and speed word.</summary>
    public static SpeakerTimeline Play(SpeakerSound sound, SpeakerConditions conditions) => sound switch
    {
        SpeakerSound.Beep => Beep(conditions),
        SpeakerSound.Sequence5ec7 => Sequence5ec7(conditions),
        SpeakerSound.Sweep5e3b => Wrapped(conditions, FourRegisterEntry, FourRegisterExit, 0x100, 0x4000, 1, 0x1000, 0x80),
        SpeakerSound.Sweep5e56 => Sweep5e56(conditions),
        SpeakerSound.Sweep5e83 => Sweep5e83(conditions),
        SpeakerSound.Sweep5eac => Wrapped(conditions, FourRegisterEntry, FourRegisterExit, 0x300, 0x1000, 2, 0x200, 0x08),
        SpeakerSound.Sweep5ed7 => Wrapped(conditions, FourRegisterEntry, FourRegisterExit, 0x200, 0x3000, 0x20, 0xe00, 0x08),
        SpeakerSound.Sweep5ef2 => Wrapped(conditions, FourRegisterEntry, FourRegisterExit, 0x800, 0x1800, 0x47, 0x800, 0x08),
        SpeakerSound.Sweep5fa6 => Wrapped(conditions, FiveRegisterEntry, FiveRegisterExit, 0x2f8, 0x320, 0xffff, 0x50, 0xf00),
        SpeakerSound.Sweep5fc3 => Wrapped(conditions, FiveRegisterEntry, FiveRegisterExit, 0x492, 0x4c0, 0xffff, 0x5c, 0xb00),
        SpeakerSound.Sweep5fe0 => Wrapped(conditions, FiveRegisterEntry, FiveRegisterExit, 0x400, 0x1000, 1, 0x200, 0x80),
        _ => throw new ArgumentOutOfRangeException(nameof(sound), sound, "Not a speaker sound."),
    };

    /// <summary>
    /// <c>beep</c> (<c>5c95</c>): skipped when <c>[54d]</c> is not 0 (3 instructions); otherwise <c>speaker_start</c> with divisor 0x500, <c>speaker_set_divisor</c> with a count of
    /// 0x4000 and <c>speaker_stop</c>.
    /// </summary>
    public static SpeakerTimeline Beep(SpeakerConditions conditions)
    {
        var speaker = new SpeakerRecorder();
        if (conditions.SoundOff)
        {
            speaker.Tick(3); // CMP, JNZ, RET
            return speaker.Build();
        }

        speaker.Tick(6); // CMP, JNZ, three PUSH, MOV BX
        Start(speaker, 0x500);
        speaker.Tick(1); // MOV CX
        SetDivisor(speaker, conditions, 0x500, 0x4000);
        Stop(speaker);
        speaker.Tick(4); // three POP, RET
        return speaker.Build();
    }

    /// <summary>
    /// <c>FUN_5d09</c>, the sound sequence player: <paramref name="index"/> 0 to 2 picks a record of the table at <c>CS:5d9b</c>. Each note is a duration byte (the count is that byte
    /// times 256) and a divisor; the divisor 0xffff is a rest (speaker off for the count, then the next note's divisor is programmed); a zero duration ends the sequence.
    /// An index above 2 would read other bytes of the code segment as pointers and is refused (U2-01).
    /// </summary>
    public static SpeakerTimeline Sequence(SpeakerConditions conditions, int index)
    {
        if (index is < 0 or >= SequenceCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The sound sequence table has three entries.");
        }

        return Sequence(conditions, Sequences[index]);
    }

    // The player over any record, so the rest path (no table record has a rest) can be checked.
    internal static SpeakerTimeline Sequence(SpeakerConditions conditions, (byte Duration, ushort Divisor)[] notes)
    {
        var speaker = new SpeakerRecorder();
        RunSequence(speaker, conditions, notes);
        return speaker.Build();
    }

    /// <summary><c>FUN_5ec7</c>: skipped when <c>[54d]</c> is not 0 (3 instructions); otherwise sequence 0 (the walking sound).</summary>
    public static SpeakerTimeline Sequence5ec7(SpeakerConditions conditions)
    {
        var speaker = new SpeakerRecorder();
        if (conditions.SoundOff)
        {
            speaker.Tick(3); // CMP, JNZ, RET
            return speaker.Build();
        }

        speaker.Tick(5); // CMP, JNZ, PUSH BX, MOV BX, CALL
        RunSequence(speaker, conditions, Sequences[0]);
        speaker.Tick(2); // POP BX, RET
        return speaker.Build();
    }

    /// <summary>
    /// <c>tone_sweep</c> (<c>5da9</c>) called directly: skipped when <c>[54d]</c> is not 0. The divisor moves between <paramref name="start"/> and <paramref name="end"/> by
    /// <paramref name="step"/> per note, <paramref name="steps"/> notes in all (0 means 65,536); each note lasts <c>dwell / 2</c> counts of the length loop (0 means 65,536).
    /// A step from 1 to 0x8000 starts at <paramref name="start"/> and rises; any other step is subtracted from 0 and the sweep starts at <paramref name="end"/> and falls. The sweep turns
    /// round at the ends and runs until the notes are used up.
    /// </summary>
    public static SpeakerTimeline ToneSweep(SpeakerConditions conditions, ushort start, ushort end, ushort step, ushort steps, ushort dwell)
    {
        var speaker = new SpeakerRecorder();
        RunToneSweep(speaker, conditions, start, end, step, steps, dwell);
        return speaker.Build();
    }

    /// <summary>
    /// <c>sound_sweep_a</c> (<c>5e56</c>; no caller was found): 24 notes, the divisor rising from 0x600 by 0x40 and the count falling from 0x400 by 0x20 while it stays above 0x100.
    /// </summary>
    public static SpeakerTimeline Sweep5e56(SpeakerConditions conditions)
    {
        var speaker = new SpeakerRecorder();
        if (conditions.SoundOff)
        {
            speaker.Tick(3); // CMP, JNZ, RET
            return speaker.Build();
        }

        speaker.Tick(8); // CMP, JNZ, four PUSH, MOV DX, MOV BX
        ushort divisor = 0x600;
        ushort count = 0x400;
        Start(speaker, divisor);
        do
        {
            speaker.Tick(1); // MOV CX,DX
            SetDivisor(speaker, conditions, divisor, count);
            divisor += 0x40;
            count -= 0x20;
            speaker.Tick(4); // ADD, SUB, CMP, JNBE
        }
        while (count > 0x100);

        Stop(speaker);
        speaker.Tick(5); // four POP, RET
        return speaker.Build();
    }

    /// <summary>
    /// <c>FUN_5e83</c> (<c>5e83</c>): 33 notes, the divisor falling from 0x800 by 0x40 down to 0 (the loop ends when the subtraction goes negative) and the count from 0x100 by 2. The last
    /// note is divisor 0, which the PIT counts as 65,536.
    /// </summary>
    public static SpeakerTimeline Sweep5e83(SpeakerConditions conditions)
    {
        var speaker = new SpeakerRecorder();
        if (conditions.SoundOff)
        {
            speaker.Tick(3); // CMP, JNZ, RET
            return speaker.Build();
        }

        speaker.Tick(7); // CMP, JNZ, four PUSH, MOV BX
        int divisor = 0x800;
        ushort count = 0x100;
        Start(speaker, (ushort)divisor);
        speaker.Tick(1); // MOV DX
        do
        {
            speaker.Tick(1); // MOV CX,DX
            SetDivisor(speaker, conditions, (ushort)divisor, count);
            count -= 2;
            divisor -= 0x40;
            speaker.Tick(3); // SUB DX, SUB BX, JNS
        }
        while (divisor >= 0);

        Stop(speaker);
        speaker.Tick(5); // four POP, RET
        return speaker.Build();
    }

    private static SpeakerTimeline Wrapped(SpeakerConditions conditions, int entry, int exit, ushort start, ushort end, ushort step, ushort steps, ushort dwell)
    {
        var speaker = new SpeakerRecorder();
        speaker.Tick(entry);
        RunToneSweep(speaker, conditions, start, end, step, steps, dwell);
        speaker.Tick(exit);
        return speaker.Build();
    }

    // 5d09-5d5c. The instructions of the CALL belong to the caller.
    private static void RunSequence(SpeakerRecorder speaker, SpeakerConditions conditions, (byte Duration, ushort Divisor)[] notes)
    {
        if (conditions.SoundOff)
        {
            speaker.Tick(11); // four PUSH, CMP, JNZ, four POP, RET
            return;
        }

        speaker.Tick(9); // four PUSH, CMP, JNZ, SHL, MOV BP, MOV BX
        Start(speaker, notes[0].Divisor);
        for (int i = 0; ; i++)
        {
            speaker.Tick(4); // MOV CL, MOV CH, CMP, JZ
            if (i >= notes.Length)
            {
                break; // the zero duration of the record
            }

            (byte duration, ushort divisor) = notes[i];
            ushort count = (ushort)(duration << 8);
            speaker.Tick(3); // MOV BX, CMP, JZ
            if (divisor == 0xffff)
            {
                Stop(speaker);
                speaker.Tick(SpeakerTiming.SpinInstructions(count, conditions.DelayWord));
                ushort next = i + 1 < notes.Length ? notes[i + 1].Divisor : (ushort)0; // the divisor word of the next record, 0 after the last
                speaker.Tick(1); // MOV BX,[BP+4]
                Start(speaker, next);
                speaker.Tick(2); // ADD BP, JMP
            }
            else
            {
                SetDivisor(speaker, conditions, divisor, count);
                speaker.Tick(3); // JMP, ADD BP, JMP
            }
        }

        Stop(speaker);
        speaker.Tick(5); // four POP, RET
    }

    // 5da9-5e3a.
    private static void RunToneSweep(SpeakerRecorder speaker, SpeakerConditions conditions, ushort start, ushort end, ushort step, ushort steps, ushort dwell)
    {
        if (conditions.SoundOff)
        {
            speaker.Tick(4); // CMP, JZ, JMP, RET
            return;
        }

        // 12 = CMP, JZ, five PUSH, SHR BP, three MOV to CS, MOV BX,AX.
        speaker.Tick(12);
        ushort count = (ushort)(dwell >> 1);
        Start(speaker, start);
        speaker.Tick(3); // MOV AX,0, SUB AX,[step], JS
        ushort magnitude = (ushort)(0 - step);
        bool rising = (magnitude & 0x8000) != 0;
        ushort increment = rising ? step : magnitude;
        int remaining = steps == 0 ? 0x10000 : steps;
        ushort current;
        if (rising)
        {
            current = start;
            speaker.Tick(2); // 5dde: MOV AX, MOV CS:[5da7],AX
        }
        else
        {
            current = end;
            speaker.Tick(4); // MOV CS:[step],AX, JMP 5e07, then MOV AX, MOV CS:[5da7],AX
        }

        while (true)
        {
            speaker.Tick(2); // MOV BX, MOV CX,BP
            SetDivisor(speaker, conditions, current, count);
            speaker.Tick(2); // DEC DX, JZ
            if (--remaining == 0)
            {
                break;
            }

            speaker.Tick(5); // MOV AX, ADD or SUB, MOV, CMP, JB or JNBE
            if (rising)
            {
                current += increment;
                if (current >= end)
                {
                    rising = false;
                    current = end;
                    speaker.Tick(2); // 5e07: MOV AX, MOV CS:[5da7],AX
                }
            }
            else
            {
                current -= increment;
                if (current <= start)
                {
                    rising = true;
                    current = start;
                    speaker.Tick(3); // JMP 5dde, MOV AX, MOV CS:[5da7],AX
                }
            }
        }

        Stop(speaker);
        speaker.Tick(6); // five POP, RET
    }

    // 5cb2, speaker_start: PIT mode 3 and divisor, then the gate on (the sound flag was tested by the caller).
    private static void Start(SpeakerRecorder speaker, ushort divisor)
    {
        speaker.Tick(8); // CALL, PUSH, MOV AL, OUT 43h, MOV AX,BX, OUT 42h, MOV AL,AH, OUT 42h
        speaker.SetDivisor(divisor);
        speaker.Tick(6); // IN, MOV CS:[5c90],AL, CMP, JNZ, OR, OUT 61h
        speaker.GateOn();
        speaker.Tick(2); // POP, RET
    }

    // 5cd2, speaker_set_divisor: a new divisor, then the length loop.
    private static void SetDivisor(SpeakerRecorder speaker, SpeakerConditions conditions, ushort divisor, ushort count)
    {
        speaker.Tick(5); // CALL, MOV AX,BX, OUT 42h, MOV AL,AH, OUT 42h
        speaker.SetDivisor(divisor);
        speaker.Tick(SpeakerTiming.SpinInstructions(count, conditions.DelayWord));
        speaker.Tick(1); // RET
    }

    // 5ce4, speaker_stop: port 61h back to the saved value (the gate off).
    private static void Stop(SpeakerRecorder speaker)
    {
        speaker.Tick(4); // CALL, PUSH, MOV AL,CS:[5c90], OUT 61h
        speaker.GateOff();
        speaker.Tick(2); // POP, RET
    }
}
