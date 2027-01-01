using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerConditionsTests.SteadySoundFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class FootstepsTests
{
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void Footsteps_GivenTheStartSpeed_ShouldBeTonesAndTheWaitsBetweenThem(bool horse, int tones)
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
    public void Footsteps_GivenTheSoundOff_ShouldHaveNoNotes()
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        SpeakerTimeline walk = SpeakerRoutines.Footsteps(speed, soundOff: true, horse: false);

        // Assert.
        walk.Notes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Footsteps_GivenTheSteadySwitchOn_ShouldBeTheSameAtLevelOneAsAtLevelTwentySevenWaitsIncluded(bool horse)
    {
        // Arrange.
        var levels = EveryLevel();
        SpeakerTimeline fastest = SpeakerRoutines.Footsteps(levels.First(), false, horse);

        // Act and assert.
        foreach (GameSpeed speed in levels)
        {
            SpeakerTimeline steady = SpeakerRoutines.Footsteps(speed, false, horse, steady: true);
            steady.TotalInstructions.ShouldBe(fastest.TotalInstructions);
            steady.Notes.ShouldBe(fastest.Notes);
        }

        SpeakerRoutines.Footsteps(levels.Last(), false, horse).TotalInstructions.ShouldBeGreaterThan(fastest.TotalInstructions);
    }

    [Fact]
    public void Footsteps_GivenTheSteadySwitchOnAndTheSoundOff_ShouldStaySilent()
    {
        var slowest = EveryLevel().Last();

        SpeakerRoutines.Footsteps(slowest, soundOff: true, horse: false, steady: true).Notes.ShouldBeEmpty();
        SpeakerConditions.From(slowest, soundOff: true, steady: true).ShouldBe(new SpeakerConditions(true, 0));
    }
}
