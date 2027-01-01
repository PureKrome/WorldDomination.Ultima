using static WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests.SpaceFlightFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests;

/// <summary>The speaker calls of the flight (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites": <c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>).</summary>
public sealed class PressTests
{
    [Fact]
    public void Press_GivenLandOnEarth_ShouldEndWithTheSpeakerOff()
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

    [Theory]
    [InlineData(SpaceKey.West, "LEFT\rCMD: ", 0x20, 0x40)]
    [InlineData(SpaceKey.East, "RIGHT\rCMD: ", 0xdf, 0x40)]
    [InlineData(SpaceKey.North, "CLIMB\rCMD: ", 0x80, 0x10)]
    [InlineData(SpaceKey.South, "DIVE\rCMD: ", 0x80, 0x6f)]
    public void Press_GivenASteeringKey_ShouldMoveTheVanishingPoint(SpaceKey key, string text, int vanishX, int vanishY)
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());
        flight.TakeText();

        // Act.
        flight.Press(key);

        // Assert.
        flight.TakeText().ShouldBe(text);
        flight.Stars.VanishX.ShouldBe((byte)vanishX);
        flight.Stars.VanishY.ShouldBe((byte)vanishY);
    }

    [Fact]
    public void Press_GivenAnyOtherKey_ShouldOnlyCentreTheHeadingWithoutNewText()
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());
        flight.Press(SpaceKey.West);
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Other);

        // Assert.
        flight.TakeText().ShouldBeEmpty();
        flight.Stars.VanishX.ShouldBe((byte)0x80);
        flight.Stars.VanishY.ShouldBe((byte)0x40);
    }

    [Fact]
    public void Press_GivenHyperwarpWithoutFuel_ShouldRefuseAndAskAgain()
    {
        // Arrange: fuel 1 is used up by the launch.
        var flight = SpaceFlight.Begin(new SpaceFixture(fuel: 0x01).State, SpaceFixture.Random());
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Hyperwarp);

        // Assert.
        flight.TakeText().ShouldBe("NO FUEL!\rCMD: ");
        flight.Prompt.ShouldBe(SpacePrompt.Command);
    }

    [Fact]
    public void Press_GivenHyperwarpAndTypedCoordinates_ShouldFlyThereAndReportTheDestination()
    {
        // Arrange: fuel 0x0a -> 0x09 at launch (low bits 01) -> 0x08 after H (low bits 00): no off-course draw.
        var fixture = new SpaceFixture(fuel: 0x0a);
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());
        flight.TakeText();
        int framesBefore = flight.Frames;

        // Act.
        flight.Press(SpaceKey.Hyperwarp);
        flight.EnterDigit(3);
        flight.EnterDigit(3);
        flight.EnterDigit(4);

        // Assert: 126 warp-out frames (modes 0x80 down to 3), 64 more, then the hyperwarp-in.
        flight.TakeText().ShouldBe("HYPERWARP TO:\rXENO=3 YAKO=3 ZABO=4\rPREPARE FOR HYPERWARP!\rHYPERWARP ENGAGED!\rYOU ARE ORBITING VENUS.\rCMD: ");
        flight.Fuel.ShouldBe((byte)0x08);
        fixture.State.Destination.ShouldBe((byte)2);
        flight.Frames.ShouldBe(framesBefore + 126 + 64 + EngageFrames);
    }

    [Fact]
    public void Press_GivenHyperwarpToTheSun_ShouldEndTheFlight()
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture(fuel: 0x0a).State, SpaceFixture.Random());
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Hyperwarp);
        flight.EnterDigit(4);
        flight.EnterDigit(4);
        flight.EnterDigit(4);

        // Assert.
        flight.End.ShouldBe(SpaceEnd.HitTheSun);
        flight.Prompt.ShouldBe(SpacePrompt.None);
        flight.TakeText().ShouldEndWith("YOU HIT THE SUN!\r");
    }

    [Fact]
    public void Press_GivenLandInDeepSpace_ShouldDenyIt()
    {
        // Arrange.
        var fixture = new SpaceFixture(fuel: 0x0a);
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());
        flight.Press(SpaceKey.Hyperwarp);
        flight.EnterDigit(0);
        flight.EnterDigit(0);
        flight.EnterDigit(0);
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert.
        flight.TakeText().ShouldBe("LANDING REQUESTED!\rYOU ARE IN DEEP SPACE.\rREQUEST DENIED!\rCMD: ");
        fixture.State.Destination.ShouldBe(SpaceDestinations.DeepSpace);
        flight.End.ShouldBe(SpaceEnd.None);
    }

    [Fact]
    public void Press_GivenLandAtEarth_ShouldSelectTheEraFamilyAtEraFour()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert.
        flight.End.ShouldBe(SpaceEnd.Landed);
        flight.Landing.ShouldBe((byte)0);
        fixture.State.Family.ShouldBe(MapFileFamily.Era);
        fixture.State.Era.ShouldBe((byte)4);
        fixture.State.MapNumber.ShouldBe((byte)0);
        flight.TakeText().ShouldBe("LANDING REQUESTED!\rYOU ARE ORBITING EARTH.\r");
    }

    [Fact]
    public void Press_GivenLand_ShouldRunOneMoreStarPassInTheIdleModeWithTheIdleDelay()
    {
        // Arrange: 71e8 and 7222 call 6b3d then delay_loop(0x14), the delay of the idle passes.
        var fixture = new SpaceFixture();
        var frames = new List<(FlightLoop Loop, int Mode)>();
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), f => frames.Add((f.Loop, f.Mode)));
        int before = flight.Frames;
        frames.Clear();

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert.
        flight.Frames.ShouldBe(before + 1);
        frames.ShouldBe([(FlightLoop.Waiting, 0x80)]);
    }

    [Fact]
    public void Press_GivenLand_ShouldMoveTheStarsLikeAnIdlePass()
    {
        // Arrange: two identical flights.
        var landing = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());
        var idle = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());

        // Act.
        landing.Press(SpaceKey.Land);
        idle.Press(SpaceKey.Other);
        idle.Idle();

        // Assert.
        for (int i = 0; i < StarField.StarCount; i++)
        {
            landing.Stars.X(i).ShouldBe(idle.Stars.X(i));
            landing.Stars.Y(i).ShouldBe(idle.Stars.Y(i));
        }
    }

    [Fact]
    public void Press_GivenLandWhenTheBlipCounterReachesZeroWithTheSpeakerOff_ShouldDrawTheBlipOfTheExtraPass()
    {
        // Arrange: find the number of idle passes after which the next pass draws the blip (the speaker off, the counter at 0).
        int idlePasses = 0;
        var probeRandom = new FixedRandom();
        var probe = SpaceFlight.Begin(new SpaceFixture().State, probeRandom);
        int draws = probeRandom.Calls;
        while (probeRandom.Calls == draws)
        {
            probe.Idle();
            idlePasses++;
        }

        var random = new FixedRandom([.. Enumerable.Repeat((byte)5, 64)]);
        var flight = SpaceFlight.Begin(new SpaceFixture().State, random);
        for (int i = 0; i < idlePasses - 1; i++)
        {
            flight.Idle();
        }

        random.Calls.ShouldBe(draws);
        flight.TakeSpeakerEvents();

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert: the extra pass drew, so it started the speaker; then 723e stopped it.
        random.Calls.ShouldBe(draws + 1);
        flight.LastBlipDivisor.ShouldBe(0x600);
        flight.TakeSpeakerEvents().Select(e => e.Action).ShouldBe([FlightSpeakerAction.Start, FlightSpeakerAction.SetDivisor, FlightSpeakerAction.Stop]);
        flight.SpeakerOff.ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenLandAtAPlanet_ShouldSelectThePlanetFamilyWithTheDestinationNumber()
    {
        // Arrange: launched from Mars (3).
        var fixture = new SpaceFixture();
        fixture.State.Destination = 3;
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert.
        flight.End.ShouldBe(SpaceEnd.Landed);
        fixture.State.Family.ShouldBe(MapFileFamily.Planet);
        fixture.State.Era.ShouldBe((byte)3);
        fixture.State.Destination.ShouldBe((byte)3);
    }

    [Fact]
    public void Press_GivenTheFlightHasEnded_ShouldIgnoreTheKey()
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture(armour: 0).State, SpaceFixture.Random());
        flight.TakeText();

        // Act.
        flight.Press(SpaceKey.Land);

        // Assert.
        flight.TakeText().ShouldBeEmpty();
    }
}
