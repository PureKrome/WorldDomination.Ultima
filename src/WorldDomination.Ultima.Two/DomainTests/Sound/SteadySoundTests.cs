using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.DomainTests.Sound;

// U2-H8 (#301): with the steady switch every speaker length is that of the fastest speed; with it off the lengths follow the speed word as in the original.
public sealed class SteadySoundTests
{
    private static List<GameSpeed> EveryLevel()
    {
        // From the start speed (level 27) one Ctrl+Left step at a time to the slowest (level 1).
        var levels = new List<GameSpeed>();
        var speed = new GameSpeed();
        levels.Add(new GameSpeed { Value = speed.Value });
        while (speed.Slower())
        {
            levels.Add(new GameSpeed { Value = speed.Value });
        }

        foreach (GameSpeed level in levels)
        {
            level.Rebuild();
        }

        return levels;
    }

    private static List<SpeakerSound> AllSounds() => [.. Enum.GetValues<SpeakerSound>()];

    [Fact]
    public void Levels_CoverTheSlowestAndTheFastest()
    {
        var levels = EveryLevel();

        levels.First().Level.ShouldBe(GameSpeed.LevelCount);
        levels.Last().Level.ShouldBe(1);
        levels.Last().DelayRounds(SpeakerTiming.SpinDelayIndex).ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Off_TheDelayWordFollowsTheSpeed_AndEveryTimelineIsTheFaithfulOne()
    {
        // Arrange.
        var levels = EveryLevel();

        // Act and assert: the default (off) is the call without the switch, at every level; slow levels give longer tones.
        foreach (GameSpeed speed in levels)
        {
            SpeakerConditions off = SpeakerConditions.From(speed, soundOff: false, steady: false);
            off.ShouldBe(SpeakerConditions.From(speed, soundOff: false));
            off.DelayWord.ShouldBe((ushort)speed.DelayRounds(SpeakerTiming.SpinDelayIndex));
            foreach (SpeakerSound sound in AllSounds())
            {
                SpeakerRoutines.Play(sound, off).TotalInstructions.ShouldBe(SpeakerRoutines.Play(sound, SpeakerConditions.From(speed, false)).TotalInstructions);
            }

            SpeakerTimeline walk = SpeakerRoutines.Footsteps(speed, false, horse: true, steady: false);
            SpeakerTimeline faithful = SpeakerRoutines.Footsteps(speed, false, horse: true);
            walk.TotalInstructions.ShouldBe(faithful.TotalInstructions);
            walk.Notes.ShouldBe(faithful.Notes);
        }

        SpeakerRoutines.Beep(SpeakerConditions.From(levels.Last(), false)).TotalInstructions
            .ShouldBeGreaterThan(SpeakerRoutines.Beep(SpeakerConditions.From(levels.First(), false)).TotalInstructions * 5);
    }

    [Fact]
    public void On_EveryToneIsTheSameAtEveryLevel_AsAtTheFastest()
    {
        // Arrange.
        var levels = EveryLevel();
        SpeakerConditions fastest = SpeakerConditions.From(levels.First(), false);

        // Act and assert: the combat sounds, the blocked beep and every other sound, notes and length.
        foreach (GameSpeed speed in levels)
        {
            SpeakerConditions steady = SpeakerConditions.From(speed, soundOff: false, steady: true);
            steady.ShouldBe(fastest);
            foreach (SpeakerSound sound in AllSounds())
            {
                SpeakerTimeline expected = SpeakerRoutines.Play(sound, fastest);
                SpeakerTimeline actual = SpeakerRoutines.Play(sound, steady);
                actual.TotalInstructions.ShouldBe(expected.TotalInstructions);
                actual.Notes.ShouldBe(expected.Notes);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void On_TheFootstepsAreTheSameAtLevelOneAsAtLevelTwentySeven_WaitsIncluded(bool horse)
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
    public void On_WithTheSoundOff_StaysSilent()
    {
        var slowest = EveryLevel().Last();

        SpeakerRoutines.Footsteps(slowest, soundOff: true, horse: false, steady: true).Notes.ShouldBeEmpty();
        SpeakerConditions.From(slowest, soundOff: true, steady: true).ShouldBe(new SpeakerConditions(true, 0));
    }
}
