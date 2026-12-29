using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The speaker during the space flight (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites": <c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>).</summary>
public sealed partial class GameSessionTests
{
    // 6e30 starts the speaker at 0x2200 before the first star pass.
    private const ushort FlightSweepStart = 0x2200;

    [Fact]
    public void Press_LInARocket_SweepsTheSpeakerFromTheFirstPass()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 20);

        // Assert: the first note is the start divisor, then it falls by one a star.
        var first = heard.Timelines[0].Notes;
        first[0].Audible.ShouldBeTrue();
        first[0].Divisor.ShouldBe(FlightSweepStart);
        first[1].Divisor.ShouldBe((ushort)(FlightSweepStart - 1));
    }

    [Fact]
    public void Press_LInARocket_SoundsEachPassForAsLongAsThePassLasts()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert: the notes of every timeline fill it, and a pass is at least the 64 stars.
        heard.Timelines.ShouldAllBe(t => t.Notes.Sum(n => n.Instructions) == t.TotalInstructions);
        heard.Timelines.ShouldAllBe(t => t.TotalInstructions >= CommandTiming.StarPassInstructions);
    }

    [Fact]
    public void Press_LInARocketWithTheSoundOff_IsSilent()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;
        PressAndAdvance(session, BiosKeys.CtrlS);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert.
        session.SoundOff.ShouldBeTrue();
        heard.Timelines.ShouldBeEmpty();
    }

    private sealed class TimelineRecorder : ISpeakerOutput
    {
        public List<SpeakerTimeline> Timelines { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action) => Timelines.AddRange(action);
    }
}
