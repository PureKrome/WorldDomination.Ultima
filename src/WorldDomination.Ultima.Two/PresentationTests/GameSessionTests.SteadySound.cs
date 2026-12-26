using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H8 (#301): the sounds keep the fastest-speed timing at a slow game speed when the steady switch is on.
public sealed partial class GameSessionTests
{
    private sealed class TimelineSpeaker : ISpeakerOutput
    {
        public List<SpeakerTimeline> Timelines { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
            foreach (SpeakerTimeline timeline in action)
            {
                Timelines.Add(timeline);
            }
        }
    }

    private ushort _lastSpeedWord;

    // A refused step south on foot at the slowest speed: the two footsteps and the beep, with the timelines the session hands the speaker.
    private List<SpeakerTimeline> SlowBlockedStep(bool steady)
    {
        _extras = new GameEnhancements { SteadySound = steady };
        var session = StartedWorld(neighbourTile: WaterTile);
        for (int i = 0; i < GameSpeed.LevelCount; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        _lastSpeedWord = session.Speed.Value;
        var speaker = new TimelineSpeaker();
        session.Speaker = speaker;
        PressAndAdvance(session, BiosKeys.Down);
        return speaker.Timelines;
    }

    [Fact]
    public void Steady_On_ASlowBlockedStep_SoundsTheFastestSpeedTimelines()
    {
        // Act.
        var heard = SlowBlockedStep(steady: true);

        // Assert: the walk and the beep are those of the start speed, silent waits included.
        var fast = new GameSpeed();
        heard.Count.ShouldBe(2);
        heard[0].TotalInstructions.ShouldBe(SpeakerRoutines.Footsteps(fast, false, horse: false).TotalInstructions);
        heard[1].TotalInstructions.ShouldBe(SpeakerRoutines.Beep(SpeakerConditions.From(fast, false)).TotalInstructions);
    }

    [Fact]
    public void Steady_Off_ASlowBlockedStep_SoundsTheLongerOriginalTimelines()
    {
        // Act.
        var heard = SlowBlockedStep(steady: false);

        // Assert.
        var slow = new GameSpeed { Value = _lastSpeedWord };
        slow.Rebuild();
        heard.Count.ShouldBe(2);
        heard[0].TotalInstructions.ShouldBe(SpeakerRoutines.Footsteps(slow, false, horse: false).TotalInstructions);
        heard[1].TotalInstructions.ShouldBe(SpeakerRoutines.Beep(SpeakerConditions.From(slow, false)).TotalInstructions);
        heard[1].TotalInstructions.ShouldBeGreaterThan(SpeakerRoutines.Beep(SpeakerConditions.From(new GameSpeed(), false)).TotalInstructions * 5);
    }

    // The frames from the killing blow to the closing text, and the length of the longest sound the session played, at a slow speed.
    private (int Frames, long LongestToneInstructions) SlowEnding(bool steady)
    {
        _extras = new GameEnhancements { SteadySound = steady };
        var session = StartedMinaxFight(health: 0x08);
        for (int i = 0; i < GameSpeed.LevelCount; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        var speaker = new TimelineSpeaker();
        session.Speaker = speaker;
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        int frames = 0;
        while (!Screen(session).Contains("SAVED THE UNIVERSE", StringComparison.Ordinal) && frames < 20_000)
        {
            session.Advance(TimeSpan.FromMilliseconds(100));
            frames++;
        }

        return (frames, speaker.Timelines.Max(t => t.TotalInstructions));
    }

    [Fact]
    public void Steady_On_TheEndingKeepsTheOriginalWait_WhileTheToneIsTheSteadyOne()
    {
        // Act.
        var on = SlowEnding(steady: true);
        var off = SlowEnding(steady: false);

        // Assert: the game's pace is the same, the sound is not.
        on.Frames.ShouldBe(off.Frames);
        on.LongestToneInstructions.ShouldBeLessThan(off.LongestToneInstructions);
    }
}
