using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.DomainTests.Sound;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class SpeakerRoutinesTests
{
    private static readonly SpeakerConditions StartSpeed = new(false, 0);

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void Footsteps_AtTheStartSpeed_AreTonesAndTheWaitsBetweenThem(bool horse, int tones)
    {
        // Arrange: each 5ec7 is 6,463 instructions. The wait is 3 + 255 passes of 71 + delay_loop(0x10); the last one 2 + delay_loop(0x12); delay_loop is 4 + 28 a round.
        var speed = new GameSpeed();
        long wait = 3 + (255 * (71 + 4 + (28 * speed.DelayRounds(0x10))));
        long tail = 2 + 4 + (28 * speed.DelayRounds(0x12));

        // Act.
        SpeakerTimeline walk = SpeakerRoutines.Footsteps(speed, soundOff: false, horse);

        // Assert.
        walk.TotalInstructions.ShouldBe((tones * 6_463L) + ((tones - 1) * wait) + tail);
        walk.Notes.Count(note => note.Audible).ShouldBe(tones);
    }

    [Fact]
    public void Footsteps_WithTheSoundOff_HaveNoNotes()
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        SpeakerTimeline walk = SpeakerRoutines.Footsteps(speed, soundOff: true, horse: false);

        // Assert.
        walk.Notes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 4)]
    [InlineData(0x7fff, 0x8000)]
    [InlineData(0x8000, 0x8001)]
    [InlineData(0x8001, 1)]
    [InlineData(0xffff, 1)]
    public void InnerPasses_FollowsTheSignOfTheDecrementedWord(int word, int expected)
    {
        SpeakerTiming.InnerPasses((ushort)word).ShouldBe(expected);
    }

    [Fact]
    public void SpinInstructions_CountOfZeroRunsAFullTurn()
    {
        SpeakerTiming.SpinInstructions(0, 0).ShouldBe(65536L * 5);
        SpeakerTiming.SpinInstructions(10, 2).ShouldBe(10L * 9);
    }

    [Fact]
    public void Conditions_ReadTheDelayWordFromTheSpeedTable()
    {
        // Arrange: speed 0x68a * 2 makes entry 6 (base word 3) equal (0x68a * 3) / 0x68a = 3.
        var speed = new GameSpeed { Value = 0x0d14 };
        speed.Rebuild();

        // Act and assert.
        SpeakerConditions.From(new GameSpeed(), soundOff: false).DelayWord.ShouldBe((ushort)0);
        SpeakerConditions.From(speed, soundOff: true).ShouldBe(new SpeakerConditions(true, 3));
    }

    [Fact]
    public void Beep_IsOneToneOfDivisor0x500()
    {
        // Act.
        var timeline = SpeakerRoutines.Beep(StartSpeed);

        // Assert: from the gate on to the gate off 13 + 0x4000 x 5 instructions; the whole call adds 26 more.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x500, 13 + (0x4000 * 5))]);
        timeline.TotalInstructions.ShouldBe(39 + (0x4000 * 5));
        timeline.Notes[0].Frequency.ShouldBe(932.17, 0.01);
        timeline.Notes[0].Microseconds.ShouldBe(163_866);
    }

    [Fact]
    public void Beep_AtASlowerSpeedSpinsLonger()
    {
        // Arrange: [58c] = 3 makes four inner passes, 11 instructions per count.
        var timeline = SpeakerRoutines.Beep(new SpeakerConditions(false, 3));

        // Assert.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x500, 13 + (0x4000 * 11))]);
    }

    [Fact]
    public void SequenceZero_IsOneToneOfDivisor0x4000()
    {
        // Act.
        var timeline = SpeakerRoutines.Sequence5ec7(StartSpeed);

        // Assert: count 5 x 256 = 1280 passes of 5; 26 instructions around it while sounding; 63 around the whole call.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x4000, 26 + (1280 * 5))]);
        timeline.TotalInstructions.ShouldBe(6463);
        timeline.Notes[0].Frequency.ShouldBe(72.82, 0.01);
    }

    [Fact]
    public void SequenceOne_IsOneShortToneOfDivisor0x100()
    {
        // Act: duration 1 is a count of 256.
        var timeline = SpeakerRoutines.Sequence(StartSpeed, 1);

        // Assert.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 26 + (256 * 5))]);
        timeline.TotalInstructions.ShouldBe(1336);
        SpeakerRoutines.Sequence(StartSpeed, 2).Notes.ShouldBe(timeline.Notes);
    }

    [Fact]
    public void Sequence_ARestSilencesTheSpeakerForItsCountThenProgramsTheNextDivisor()
    {
        // Act: a tone (count 256), a rest (count 512), a tone (count 256).
        var timeline = SpeakerRoutines.Sequence(StartSpeed, [(1, 0x100), (2, 0xffff), (1, 0x200)]);

        // Assert: 2 + 7 + (6 + 1,280) + 3 + 7 + 4 = 1,309 sounding; then the stop's 2, the count 2,560, the MOV, the start's 14 = 2,577 of silence;
        // then 2 + 2 + 7 + (5 + 1,280 + 1) + 3 + 4 + 4 = 1,308 sounding.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 1309), new SpeakerNote(false, 0, 2577), new SpeakerNote(true, 0x200, 1308)]);
        timeline.Notes[1].Frequency.ShouldBe(0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Sequence_RefusesAnIndexOutsideTheTable(int index)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => SpeakerRoutines.Sequence(StartSpeed, index));
    }

    [Fact]
    public void EverySound_WithTheSoundOffRunsOnlyItsGuard()
    {
        // Arrange.
        var off = new SpeakerConditions(true, 0);

        // Act and assert: the number of instructions up to the RET, and nothing sounds.
        var expected = new Dictionary<SpeakerSound, long>
        {
            [SpeakerSound.Beep] = 3,
            [SpeakerSound.Sequence5ec7] = 3,
            [SpeakerSound.Sweep5e56] = 3,
            [SpeakerSound.Sweep5e83] = 3,
            [SpeakerSound.Sweep5e3b] = 10 + 4 + 5,
            [SpeakerSound.Sweep5eac] = 10 + 4 + 5,
            [SpeakerSound.Sweep5ed7] = 10 + 4 + 5,
            [SpeakerSound.Sweep5ef2] = 10 + 4 + 5,
            [SpeakerSound.Sweep5fa6] = 11 + 4 + 6,
            [SpeakerSound.Sweep5fc3] = 11 + 4 + 6,
            [SpeakerSound.Sweep5fe0] = 11 + 4 + 6,
        };
        foreach ((SpeakerSound sound, long instructions) in expected)
        {
            var timeline = SpeakerRoutines.Play(sound, off);
            timeline.Notes.ShouldBeEmpty(sound.ToString());
            timeline.TotalInstructions.ShouldBe(instructions, sound.ToString());
        }

        SpeakerRoutines.Sequence(off, 0).TotalInstructions.ShouldBe(11);
        expected.Count.ShouldBe(Enum.GetValues<SpeakerSound>().Length);
    }

    [Fact]
    public void Warble5fa6_RunsDownThenUpOverEightyNotes()
    {
        // Act: 5fa6 = tone_sweep(0x2f8, 0x320, -1, 0x50, 0xf00): a count of 0x780 = 1,920 passes (9,600 instructions) per note.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5fa6, StartSpeed);

        // Assert: a short lead note at the start divisor, then 0x320 down to 0x2f9 and 0x2f8 up to 0x31f.
        var notes = timeline.Notes;
        notes.Count.ShouldBe(81);
        notes[0].ShouldBe(new SpeakerNote(true, 0x2f8, 16));
        for (int i = 0; i < 40; i++)
        {
            notes[1 + i].Divisor.ShouldBe((ushort)(0x320 - i));
            notes[41 + i].Divisor.ShouldBe((ushort)(0x2f8 + i));
        }

        notes[1].Instructions.ShouldBe(9615); // a step that goes on in the same direction: 9,600 + 15
        notes[40].Instructions.ShouldBe(9618); // turning at the bottom: + 3 (JMP and the reload)
        notes[41].Instructions.ShouldBe(9615);
        notes[80].Instructions.ShouldBe(9607); // the last step: 9,600 + 7 (RET, DEC, JZ and the gate off)
        long sum = 16 + (78 * 9615) + 9618 + 9607;
        notes.Sum(note => note.Instructions).ShouldBe(sum);
        timeline.TotalInstructions.ShouldBe(sum + 51); // 37 before the gate goes on, 14 after it goes off
        notes[1].Frequency.ShouldBe(1491.5, 0.1);
        notes[41].Frequency.ShouldBe(1569.98, 0.01);
    }

    [Fact]
    public void Warble5fc3_IsOneCycleOfNinetyTwoNotes()
    {
        // Act: 5fc3 = tone_sweep(0x492, 0x4c0, -1, 0x5c, 0xb00): count 0x580 = 1,408 passes (7,040 instructions); 46 notes down, 46 up.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5fc3, StartSpeed);

        // Assert: the lead, 0x4c0 down to 0x493, 0x492 up to 0x4bf; 90 plain steps of 7,055, the turn 7,058 and the last 7,047.
        var notes = timeline.Notes;
        notes.Count.ShouldBe(93);
        notes[0].ShouldBe(new SpeakerNote(true, 0x492, 16));
        notes[1].Divisor.ShouldBe((ushort)0x4c0);
        notes[46].ShouldBe(new SpeakerNote(true, 0x493, 7058));
        notes[47].Divisor.ShouldBe((ushort)0x492);
        notes[92].ShouldBe(new SpeakerNote(true, 0x4bf, 7047));
        timeline.TotalInstructions.ShouldBe(16 + (90 * 7055) + 7058 + 7047 + 51);
        timeline.TotalInstructions.ShouldBe(649_122);
    }

    [Fact]
    public void Sweep5ed7_IsTheEndingPassTone()
    {
        // Act: 5ed7 = tone_sweep(0x200, 0x3000, 0x20, 0xe00, 8): count 4 (20 instructions) per note; up in 368 notes, down in 368, 3,584 notes in all.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5ed7, StartSpeed);
        var notes = timeline.Notes;

        // Assert: the lead note and the first note share divisor 0x200 and merge (14 + 35).
        notes.Count.ShouldBe(3584);
        notes[0].ShouldBe(new SpeakerNote(true, 0x200, 49));
        notes[1].ShouldBe(new SpeakerNote(true, 0x220, 35));
        notes[367].ShouldBe(new SpeakerNote(true, 0x2fe0, 37)); // the top of the climb turns: + 2
        notes[368].ShouldBe(new SpeakerNote(true, 0x3000, 35)); // the descent starts at the end value
        notes[735].ShouldBe(new SpeakerNote(true, 0x220, 38)); // the bottom of the descent turns: + 3
        notes[736].ShouldBe(new SpeakerNote(true, 0x200, 35));
        notes[3583].ShouldBe(new SpeakerNote(true, 0x0e20, 27)); // the last step: 20 + 7

        // 3,584 steps of 35, five turns at the top (+2) and four at the bottom (+3), the last step 8 short, and the 14 of the lead.
        long sum = (3584 * 35) + (5 * 2) + (4 * 3) - 8 + 14;
        notes.Sum(note => note.Instructions).ShouldBe(sum);
        timeline.TotalInstructions.ShouldBe(sum + 36 + 13);
        timeline.TotalInstructions.ShouldBe(125_517);
        timeline.TotalMicroseconds.ShouldBe(251_034);
    }

    [Fact]
    public void Sweep5ed7_AtASlowerSpeedLengthensEveryStep()
    {
        // Arrange: [58c] = 2 makes 3 inner passes, 9 instructions per count, so 4 counts are 36.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5ed7, new SpeakerConditions(false, 2));

        // Assert.
        timeline.Notes[1].Instructions.ShouldBe(36 + 15);
    }

    [Fact]
    public void Sweep5e83_FallsFrom0x800ToZero()
    {
        // Act: 33 notes, divisor 0x800 - 0x40 k and count 0x100 - 2 k; the loop runs once more at divisor 0, where the subtraction first goes negative.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5e83, StartSpeed);
        var notes = timeline.Notes;

        // Assert.
        notes.Count.ShouldBe(33);
        notes[0].ShouldBe(new SpeakerNote(true, 0x800, (0x100 * 5) + 19));
        notes[1].ShouldBe(new SpeakerNote(true, 0x7c0, (0xfe * 5) + 10));
        notes[31].ShouldBe(new SpeakerNote(true, 0x040, (0xc2 * 5) + 10));
        notes[32].ShouldBe(new SpeakerNote(true, 0, (0xc0 * 5) + 8));
        notes[32].Frequency.ShouldBe(18.2, 0.01);
        long sum = ((0x100 * 33) - (2 * 528)) * 5 + 19 + (31 * 10) + 8;
        notes.Sum(note => note.Instructions).ShouldBe(sum);
        timeline.TotalInstructions.ShouldBe(sum + 21 + 7);
        timeline.TotalInstructions.ShouldBe(37_325);
    }

    [Fact]
    public void Sweep5e56_RisesWhileTheLengthFalls()
    {
        // Act: 24 notes, divisor 0x600 + 0x40 k and count 0x400 - 0x20 k.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5e56, StartSpeed);
        var notes = timeline.Notes;

        // Assert.
        notes.Count.ShouldBe(24);
        notes[0].ShouldBe(new SpeakerNote(true, 0x600, (0x400 * 5) + 19));
        notes[1].ShouldBe(new SpeakerNote(true, 0x640, (0x3e0 * 5) + 11));
        notes[23].ShouldBe(new SpeakerNote(true, 0x600 + (0x40 * 23), (0x120 * 5) + 9));
        long sum = ((0x400 * 24) - (0x20 * 276)) * 5 + 19 + (22 * 11) + 9;
        notes.Sum(note => note.Instructions).ShouldBe(sum);
        timeline.TotalInstructions.ShouldBe(sum + 22 + 7);
        timeline.TotalInstructions.ShouldBe(79_019);
    }

    [Theory]
    [InlineData(SpeakerSound.Sweep5e3b, 0x100, 0x1000)]
    [InlineData(SpeakerSound.Sweep5eac, 0x300, 0x200)]
    [InlineData(SpeakerSound.Sweep5ef2, 0x800, 0x800)]
    [InlineData(SpeakerSound.Sweep5fc3, 0x492, 0x5c)]
    [InlineData(SpeakerSound.Sweep5fe0, 0x400, 0x200)]
    public void Wrappers_StartAtTheirDivisorAndUseUpTheirSteps(SpeakerSound sound, int firstDivisor, int steps)
    {
        // Act.
        var timeline = SpeakerRoutines.Play(sound, StartSpeed);

        // Assert: every step is one note except where a note merges with the lead or the neighbour; the first sounding divisor is the sweep's own.
        timeline.Notes.Count.ShouldBeGreaterThanOrEqualTo(steps);
        timeline.Notes.Count.ShouldBeLessThanOrEqualTo(steps + 1);
        timeline.Notes[0].Divisor.ShouldBe((ushort)firstDivisor);
        timeline.Notes.All(note => note.Audible).ShouldBeTrue();
    }

    [Theory]
    [InlineData(SpeakerSound.Sweep5eac, 512, 49, 27, 17_975)]
    [InlineData(SpeakerSound.Sweep5ef2, 2048, 49, 27, 71_822)]
    [InlineData(SpeakerSound.Sweep5fe0, 512, 349, 327, 171_577)]
    public void Wrappers_HaveHandDerivedBusyTimes(SpeakerSound sound, int notes, long firstNote, long lastNote, long total)
    {
        // Act.
        var timeline = SpeakerRoutines.Play(sound, StartSpeed);

        // Assert: 5eac and 5ef2 count 4 (35 a step, the lead merged into the first); 5fe0 counts 0x40 (335 a step).
        // 5eac: 512 steps, no turn. 5ef2: 17 full periods of 116 steps (58 up with a turn of 2, 58 down with a turn of 3) and 58 + 18 more, so 18 turns of 2 and 17 of 3.
        // 5fe0: 512 steps, no turn. Sum = steps x step + turns + 14 (lead) - 8 (last step); total adds the set-up (36 or 37) and the tail (13 or 14).
        timeline.Notes.Count.ShouldBe(notes);
        timeline.Notes[0].Instructions.ShouldBe(firstNote);
        timeline.Notes[^1].Instructions.ShouldBe(lastNote);
        timeline.TotalInstructions.ShouldBe(total);
    }

    [Fact]
    public void Sweep5e3b_ClimbsByOneFrom0x100()
    {
        // Act: 5e3b = tone_sweep(0x100, 0x4000, 1, 0x1000, 0x80): count 0x40 = 64 passes (320 instructions) per note, 4,096 notes.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5e3b, StartSpeed);

        // Assert: the lead merges with the first note; the 4,096th note is 0x10ff.
        timeline.Notes.Count.ShouldBe(4096);
        timeline.Notes[0].ShouldBe(new SpeakerNote(true, 0x100, 14 + 335));
        timeline.Notes[4095].ShouldBe(new SpeakerNote(true, 0x10ff, 327));
        timeline.TotalInstructions.ShouldBe(36 + 14 + (4096 * 335) - 8 + 13); // lead 36, notes (the last 8 short), tail 13
    }

    [Fact]
    public void ToneSweep_ADwellOfOneMakesAFullTurnCount()
    {
        // Act: the dwell is halved to 0, and a count of 0 runs 65,536 passes.
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 1, 1, 1);

        // Assert: one note, the lead merged with the one step; 14 + 65,536 x 5 + 7.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 14 + (65536 * 5) + 7)]);
    }

    [Fact]
    public void ToneSweep_AStepOfZeroHoldsTheEndDivisor()
    {
        // Act: 0 - 0 is not negative, so the sweep falls from the end by 0 and never leaves it; the notes still stop after three steps.
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 0, 3, 4);

        // Assert: the lead at 0x100 (16 instructions), then three steps of 2 x 5 + 15, 15 and 7 merged.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 16), new SpeakerNote(true, 0x200, 25 + 25 + 17)]);
    }

    [Fact]
    public void ToneSweep_ACountOfZeroStepsRuns65536Notes()
    {
        // Act: the count of steps is decremented before the test, so 0 wraps (no hang).
        var timeline = SpeakerRoutines.ToneSweep(StartSpeed, 0x100, 0x200, 0, 0, 2);

        // Assert: the lead, then one merged note at the end divisor of 65,536 steps (spin 1 x 5): 15 each, the last 5 + 7.
        timeline.Notes.Count.ShouldBe(2);
        timeline.Notes[1].ShouldBe(new SpeakerNote(true, 0x200, (65535L * 20) + 12));
    }

    [Fact]
    public void Timeline_PlaysEveryNoteToTheSinkInOrder()
    {
        // Arrange.
        var sink = new RecordingSink();
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5e83, StartSpeed);

        // Act.
        timeline.PlayTo(sink);

        // Assert.
        sink.Notes.ShouldBe(timeline.Notes);
        timeline.NotesMicroseconds.ShouldBe(timeline.Notes.Sum(note => note.Microseconds));
        Should.Throw<ArgumentNullException>(() => timeline.PlayTo(null!));
    }

    [Fact]
    public void Play_RefusesAnUnknownSound()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => SpeakerRoutines.Play((SpeakerSound)99, StartSpeed));
    }

    [Fact]
    public void Silence_HasNoFrequency()
    {
        new SpeakerNote(false, 0, 100).Frequency.ShouldBe(0);
    }

    private sealed class RecordingSink : ISpeakerSink
    {
        public List<SpeakerNote> Notes { get; } = [];

        public void Play(SpeakerNote note) => Notes.Add(note);
    }
}
