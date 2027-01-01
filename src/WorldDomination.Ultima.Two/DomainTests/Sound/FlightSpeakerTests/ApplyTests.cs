using static WorldDomination.Ultima.Two.DomainTests.Sound.FlightSpeakerTests.FlightSpeakerFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Sound.FlightSpeakerTests;

/// <summary>The speaker of the space flight (<c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>): calls between two stars become notes of the length of the pass.</summary>
public sealed class ApplyTests
{
    [Fact]
    public void Apply_GivenAStopOutsideAPass_ShouldSilenceTheNextPass()
    {
        // Arrange.
        var speaker = new FlightSpeaker();
        speaker.Pass([new(FlightSpeakerAction.Start, 0x300, 0)], Stars, StarLength, PassLength, soundOff: false);

        // Act.
        speaker.Apply([new FlightSpeakerEvent(FlightSpeakerAction.Stop, 0, 0)], soundOff: false);
        var next = speaker.Pass([], Stars, StarLength, PassLength, soundOff: false);

        // Assert.
        next.Notes.ShouldBe([new SpeakerNote(false, 0, PassLength)]);
    }
}
