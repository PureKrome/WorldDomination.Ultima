using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests.SpeakerRoutinesFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class PlayTests
{
    [Fact]
    public void Play_GivenTheSoundOff_ShouldRunOnlyTheGuardForEverySound()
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
    public void Play_GivenSweep5fa6_ShouldRunDownThenUpOverEightyNotes()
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
    public void Play_GivenSweep5fc3_ShouldBeOneCycleOfNinetyTwoNotes()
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
    public void Play_GivenSweep5ed7_ShouldBeTheEndingPassTone()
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
    public void Play_GivenSweep5ed7AtASlowerSpeed_ShouldLengthenEveryStep()
    {
        // Arrange: [58c] = 2 makes 3 inner passes, 9 instructions per count, so 4 counts are 36.
        var timeline = SpeakerRoutines.Play(SpeakerSound.Sweep5ed7, new SpeakerConditions(false, 2));

        // Assert.
        timeline.Notes[1].Instructions.ShouldBe(36 + 15);
    }

    [Fact]
    public void Play_GivenSweep5e83_ShouldFallFrom0x800ToZero()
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
    public void Play_GivenSweep5e56_ShouldRiseWhileTheLengthFalls()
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
    public void Play_GivenEachWrapperSound_ShouldStartAtItsDivisorAndUseUpItsSteps(SpeakerSound sound, int firstDivisor, int steps)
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
    public void Play_GivenEachWrapperSound_ShouldHaveHandDerivedBusyTimes(SpeakerSound sound, int notes, long firstNote, long lastNote, long total)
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
    public void Play_GivenSweep5e3b_ShouldClimbByOneFrom0x100()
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
    public void Play_GivenAnUnknownSound_ShouldThrowArgumentOutOfRangeException()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => SpeakerRoutines.Play((SpeakerSound)99, StartSpeed));
    }
}
