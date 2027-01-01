using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerConditionsTests.SteadySoundFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerConditionsTests;

/// <summary>
/// Hand-derived checks of the speaker model. Every expected value is the instruction count of the listing (docs/ultima2/exe/ULTIMAII-sound.md), worked out here from the blocks:
/// at the start speed <c>[58c]</c> = 0, so one pass of the length loop is 3 + 2 x 1 = 5 instructions.
/// </summary>
public sealed class FromTests
{
    [Fact]
    public void From_GivenTheSpeedTable_ShouldReadTheDelayWordFromIt()
    {
        // Arrange: speed 0x68a * 2 makes entry 6 (base word 3) equal (0x68a * 3) / 0x68a = 3.
        var speed = new GameSpeed { Value = 0x0d14 };
        speed.Rebuild();

        // Act and assert.
        SpeakerConditions.From(new GameSpeed(), soundOff: false).DelayWord.ShouldBe((ushort)0);
        SpeakerConditions.From(speed, soundOff: true).ShouldBe(new SpeakerConditions(true, 3));
    }

    [Fact]
    public void From_GivenTheSteadySwitchOff_ShouldFollowTheSpeedAndKeepEveryTimelineFaithful()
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
    public void From_GivenTheSteadySwitchOn_ShouldMakeEveryToneTheSameAtEveryLevelAsAtTheFastest()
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
}
