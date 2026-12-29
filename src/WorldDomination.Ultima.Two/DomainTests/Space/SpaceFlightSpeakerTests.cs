using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

/// <summary>The speaker calls of the flight (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites": <c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>).</summary>
public sealed class SpaceFlightSpeakerTests
{
    private const ushort SweepStart = 0x2200;

    [Fact]
    public void Begin_TheFirstPass_StartsTheSpeakerAtTheSweepDivisorAndSweepsItOncePerStar()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        var passes = new List<IReadOnlyList<FlightSpeakerEvent>>();

        // Act.
        SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), flight => passes.Add(flight.TakeSpeakerEvents()));

        // Assert: 7276 with BX = 0x2200, then a set-divisor after every star; mode 0 subtracts one each time (0xffff).
        passes[0][0].ShouldBe(new FlightSpeakerEvent(FlightSpeakerAction.Start, SweepStart, 0));
        passes[0].Skip(1).ShouldBe(Enumerable.Range(1, 64).Select(star => new FlightSpeakerEvent(FlightSpeakerAction.SetDivisor, (ushort)(SweepStart - star), star)));
    }

    [Fact]
    public void Begin_TheSecondPhase_RaisesTheSweepByOnePerStar()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        var passes = new List<IReadOnlyList<FlightSpeakerEvent>>();

        // Act.
        SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), flight => passes.Add(flight.TakeSpeakerEvents()));

        // Assert: pass 129 is the first of mode 1; the divisor was 0x2200 - 128 x 64 and rises by one.
        const int Mode0Stars = 128 * 64;
        passes[128][0].ShouldBe(new FlightSpeakerEvent(FlightSpeakerAction.SetDivisor, (ushort)(SweepStart - Mode0Stars + 1), 1));
        passes[128].Count.ShouldBe(64);
    }

    [Fact]
    public void Begin_TheFirstBlipCounts_SwitchesTheSpeakerOffThenOnWithTheGameRandom()
    {
        // Arrange: a draw of 5 is the divisor ((5 & 0x1f) << 8) + 0x100.
        var fixture = new SpaceFixture();
        var events = new List<(int Frame, FlightSpeakerEvent Event)>();

        // Act.
        SpaceFlight.Begin(fixture.State, SpaceFixture.Random(5, 5, 5, 5), flight => events.AddRange(flight.TakeSpeakerEvents().Select(e => (flight.Frames, e))));

        // Assert: mode 2 starts the counter at 1, so the first blip stops the tone (7289, counter 0xe0); 224 stars later 7258 draws and 7276 starts it again, then 726b sets the same divisor.
        var afterSweep = events.Where(e => e.Frame > 2 * 128).Select(e => e.Event).ToList();
        afterSweep[0].ShouldBe(new FlightSpeakerEvent(FlightSpeakerAction.Stop, 0, 1));
        afterSweep[1].Action.ShouldBe(FlightSpeakerAction.Start);
        afterSweep[1].Divisor.ShouldBe((ushort)0x600);
        afterSweep[2].ShouldBe(afterSweep[1] with { Action = FlightSpeakerAction.SetDivisor });
    }

    [Fact]
    public void Begin_WhenTheShipExplodes_EndsWithTheSpeakerOff()
    {
        // Arrange.
        var fixture = new SpaceFixture(armour: 4);
        var events = new List<FlightSpeakerEvent>();

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), f => events.AddRange(f.TakeSpeakerEvents()));
        events.AddRange(flight.TakeSpeakerEvents());

        // Assert: 6a74 calls 7289.
        flight.SpeakerOff.ShouldBeTrue();
        events.Last(e => e.Action != FlightSpeakerAction.SetDivisor).Action.ShouldBe(FlightSpeakerAction.Stop);
    }

    [Fact]
    public void Press_LandOnEarth_EndsWithTheSpeakerOff()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());
        flight.TakeSpeakerEvents();

        // Act.
        flight.Press(SpaceKey.Land);
        var events = flight.TakeSpeakerEvents();

        // Assert: 723e calls 7289; it only stops a speaker that is on.
        flight.End.ShouldBe(SpaceEnd.Landed);
        flight.SpeakerOff.ShouldBeTrue();
        events.Where(e => e.Action != FlightSpeakerAction.SetDivisor).ShouldAllBe(e => e.Action == FlightSpeakerAction.Stop);
    }
}
