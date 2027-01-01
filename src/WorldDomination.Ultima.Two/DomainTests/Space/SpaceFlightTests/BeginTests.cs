using static WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests.SpaceFlightFixture;
using static WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests.SpaceFlightSpeakerFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests;

/// <summary>The speaker calls of the flight (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites": <c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>).</summary>
public sealed class BeginTests
{
    [Fact]
    public void Begin_GivenTheFirstPass_ShouldStartTheSpeakerAtTheSweepDivisorAndSweepItOncePerStar()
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
    public void Begin_GivenTheSecondPhase_ShouldRaiseTheSweepByOnePerStar()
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
    public void Begin_GivenTheFirstBlipCounts_ShouldSwitchTheSpeakerOffThenOnWithTheGameRandom()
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
    public void Begin_GivenTheShipExplodes_ShouldEndWithTheSpeakerOff()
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
    public void Begin_GivenAFlightFromEarth_ShouldUseOneFuelFlyTheHyperwarpInAndAskForACommand()
    {
        // Arrange.
        var fixture = new SpaceFixture(fuel: 0x10);

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Assert.
        flight.Fuel.ShouldBe((byte)0x09);
        (flight.PositionX, flight.PositionY, flight.PositionZ).ShouldBe(((byte)6, (byte)6, (byte)6));
        fixture.State.Destination.ShouldBe((byte)0);
        flight.Prompt.ShouldBe(SpacePrompt.Command);
        flight.End.ShouldBe(SpaceEnd.None);
        flight.Frames.ShouldBe(EngageFrames);
        flight.TakeText().ShouldBe("HYPERWARP ENGAGED!\rYOU ARE ORBITING EARTH.\rCMD: ");
    }

    [Fact]
    public void Begin_GivenAnyFlight_ShouldCountEveryFrameForTheHost()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        var modes = new List<int>();

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), f => modes.Add(f.Mode));

        // Assert: 128 frames of mode 0, 128 of mode 1, then the even modes 2 to 0x7e.
        modes.Count.ShouldBe(flight.Frames);
        modes.Take(128).ShouldAllBe(m => m == 0);
        modes.Skip(128).Take(128).ShouldAllBe(m => m == 1);
        modes.Skip(256).ShouldBe(Enumerable.Range(1, 63).Select(i => i * 2));
    }

    [Fact]
    public void Begin_GivenSoundBlips_ShouldDrawTheGameRandomOncePerBlipCycle()
    {
        // Arrange: in the last 63 frames (4032 stars) the blip counter runs 1 -> speaker is on from the sweep, so the first blip switches it off (counter 0xe0, no draw);
        // the next, 224 stars later, draws (counter 0x18); then every 248 stars: draws at stars 225, 473, ... 3945 = 16 draws.
        var fixture = new SpaceFixture();
        var random = new FixedRandom();

        // Act.
        SpaceFlight.Begin(fixture.State, random);

        // Assert.
        random.Calls.ShouldBe(16);
    }

    [Fact]
    public void Begin_GivenArmourBelowReflect_ShouldExplodeWithoutTouchingTheRecord()
    {
        // Arrange.
        var fixture = new SpaceFixture(armour: 4);

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Assert.
        flight.End.ShouldBe(SpaceEnd.Exploded);
        flight.Prompt.ShouldBe(SpacePrompt.None);
        flight.TakeText().ShouldEndWith("\rYOU HAVE EXPLODED!\r\r");
        fixture.Record[0x1b].ShouldBe((byte)4);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Begin_GivenReflectOrPowerArmour_ShouldSurvive(byte armour)
    {
        // Arrange.
        var fixture = new SpaceFixture(armour: armour);

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Assert.
        flight.End.ShouldBe(SpaceEnd.None);
    }

    [Fact]
    public void Begin_GivenFuelEndingInBinaryOneOne_ShouldPutTheShipOffCourse()
    {
        // Arrange: 0x04 - 1 = 0x03, low two bits both set (6e86-6e8e).
        var fixture = new SpaceFixture(fuel: 0x04);

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Assert: three draws of the star generator masked to 0-7 replace the coordinates, and the place is looked up afresh.
        string text = flight.TakeText();
        text.ShouldContain("SHIP OFF COURSE!\r");
        flight.PositionX.ShouldBeLessThan((byte)8);
        flight.PositionY.ShouldBeLessThan((byte)8);
        flight.PositionZ.ShouldBeLessThan((byte)8);
        fixture.State.Destination.ShouldBe(SpaceDestinations.Find(flight.PositionX, flight.PositionY, flight.PositionZ) ?? SpaceDestinations.DeepSpace);
    }

    [Fact]
    public void Begin_GivenADestinationAboveNine_ShouldRefuseIt()
    {
        // Arrange: the original would index the tables past their ends.
        var fixture = new SpaceFixture();
        fixture.State.Destination = 10;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => SpaceFlight.Begin(fixture.State, SpaceFixture.Random()));
    }
}
