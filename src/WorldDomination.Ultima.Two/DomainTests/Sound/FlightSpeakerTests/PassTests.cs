using static WorldDomination.Ultima.Two.DomainTests.Sound.FlightSpeakerTests.FlightSpeakerFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.FlightSpeakerTests;

/// <summary>The speaker of the space flight (<c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>): calls between two stars become notes of the length of the pass.</summary>
public sealed class PassTests
{
    [Fact]
    public void Pass_GivenAStartAndALaterDivisor_ShouldGiveTwoNotesAsLongAsThePass()
    {
        // Arrange.
        var speaker = new FlightSpeaker();
        FlightSpeakerEvent[] events =
        [
            new(FlightSpeakerAction.Start, 0x100, 0),
            new(FlightSpeakerAction.SetDivisor, 0x200, 2),
        ];

        // Act.
        var timeline = speaker.Pass(events, Stars, StarLength, PassLength, soundOff: false);

        // Assert: the end-of-pass wait runs under the last divisor.
        timeline.Notes.ShouldBe([new SpeakerNote(true, 0x100, 20), new SpeakerNote(true, 0x200, 80)]);
        timeline.TotalInstructions.ShouldBe(PassLength);
    }

    [Fact]
    public void Pass_GivenAStop_ShouldLeaveSilenceForTheRestOfThePassAndTheNextPasses()
    {
        // Arrange.
        var speaker = new FlightSpeaker();
        speaker.Pass([new(FlightSpeakerAction.Start, 0x300, 0), new(FlightSpeakerAction.Stop, 0, 1)], Stars, StarLength, PassLength, soundOff: false)
            .Notes.ShouldBe([new SpeakerNote(true, 0x300, 10), new SpeakerNote(false, 0, 90)]);

        // Act.
        var next = speaker.Pass([], Stars, StarLength, PassLength, soundOff: false);

        // Assert: the rest of the blip cycle is kept, so the rhythm holds.
        next.Notes.ShouldBe([new SpeakerNote(false, 0, PassLength)]);
    }

    [Fact]
    public void Pass_GivenNoCallsWhileTheGateIsOn_ShouldKeepTheToneForTheWholePass()
    {
        // Arrange.
        var speaker = new FlightSpeaker();
        speaker.Pass([new(FlightSpeakerAction.Start, 0x300, 0)], Stars, StarLength, PassLength, soundOff: false);

        // Act.
        var next = speaker.Pass([], Stars, StarLength, PassLength, soundOff: false);

        // Assert.
        next.Notes.ShouldBe([new SpeakerNote(true, 0x300, PassLength)]);
    }

    [Fact]
    public void Pass_GivenTheSoundFlagIsSetAtTheStart_ShouldStaySilentForTheRestOfTheFlight()
    {
        // Arrange.
        var speaker = new FlightSpeaker();

        // Act: speaker_start does not open the gate while [54d] is set; a later flag change does not open it either.
        var first = speaker.Pass([new(FlightSpeakerAction.Start, 0x300, 0), new(FlightSpeakerAction.SetDivisor, 0x310, 1)], Stars, StarLength, PassLength, soundOff: true);
        var second = speaker.Pass([new(FlightSpeakerAction.SetDivisor, 0x320, 1)], Stars, StarLength, PassLength, soundOff: false);

        // Assert.
        first.Notes.ShouldBeEmpty();
        second.Notes.ShouldBeEmpty();
        second.TotalInstructions.ShouldBe(PassLength);
    }

    [Fact]
    public void Pass_GivenTheFlagIsSetAfterTheStart_ShouldNotCutTheTone()
    {
        // Arrange.
        var speaker = new FlightSpeaker();
        speaker.Pass([new(FlightSpeakerAction.Start, 0x300, 0)], Stars, StarLength, PassLength, soundOff: false);

        // Act: speaker_set_divisor does not test [54d].
        var next = speaker.Pass([new(FlightSpeakerAction.SetDivisor, 0x310, 1)], Stars, StarLength, PassLength, soundOff: true);

        // Assert.
        next.Notes.ShouldBe([new SpeakerNote(true, 0x300, 10), new SpeakerNote(true, 0x310, 90)]);
    }
}
