using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

public sealed class SpaceFlightTests
{
    // 128 frames of mode 0, 128 of mode 1, then modes 2, 4 ... 0x7e (63 frames): the hyperwarp-in (6dfd).
    private const int EngageFrames = 128 + 128 + 63;

    [Fact]
    public void Begin_FromEarth_UsesOneFuelFliesTheHyperwarpInAndAsksForACommand()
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
    public void Begin_CountsEveryFrameForTheHost()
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
    public void Frame_ReportsTheLoopItBelongsTo()
    {
        // Arrange.
        var fixture = new SpaceFixture(fuel: 0x10);
        var frames = new List<(FlightLoop Loop, int Mode)>();
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), f => frames.Add((f.Loop, f.Mode)));
        var arrival = frames.ToList();
        frames.Clear();

        // Act: one idle pass, then a hyperwarp back to Earth.
        flight.Idle();
        var idle = frames.ToList();
        frames.Clear();
        flight.Press(SpaceKey.Hyperwarp);
        flight.EnterDigit(6);
        flight.EnterDigit(6);
        flight.EnterDigit(6);

        // Assert: Engage for modes 0 and 1, Accelerate for 2 to 0x7e; a warp counts down from 0x80 to 3, then 64 passes of mode 2, before the next hyperwarp-in.
        arrival.ShouldAllBe(f => f.Loop == (f.Mode < 2 ? FlightLoop.Engage : FlightLoop.Accelerate));
        idle.ShouldBe([(FlightLoop.Waiting, 0x80)]);
        const int WarpPasses = 126 + 64;
        frames.Count.ShouldBe(WarpPasses + EngageFrames);
        frames.Take(WarpPasses).ShouldAllBe(f => f.Loop == FlightLoop.Warp);
        frames.Skip(WarpPasses).ShouldBe(arrival);
    }

    [Fact]
    public void Begin_SoundBlips_DrawTheGameRandomOncePerBlipCycle()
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
    public void Begin_ArmourBelowReflect_ExplodesWithoutTouchingTheRecord()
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
    public void Begin_ReflectOrPowerArmour_Survives(byte armour)
    {
        // Arrange.
        var fixture = new SpaceFixture(armour: armour);

        // Act.
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random());

        // Assert.
        flight.End.ShouldBe(SpaceEnd.None);
    }

    [Fact]
    public void Begin_FuelEndingInBinaryOneOne_PutsTheShipOffCourse()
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
    public void Begin_DestinationAboveNine_IsRefused()
    {
        // Arrange: the original would index the tables past their ends.
        var fixture = new SpaceFixture();
        fixture.State.Destination = 10;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => SpaceFlight.Begin(fixture.State, SpaceFixture.Random()));
    }

    [Theory]
    [InlineData(SpaceKey.West, "LEFT\rCMD: ", 0x20, 0x40)]
    [InlineData(SpaceKey.East, "RIGHT\rCMD: ", 0xdf, 0x40)]
    [InlineData(SpaceKey.North, "CLIMB\rCMD: ", 0x80, 0x10)]
    [InlineData(SpaceKey.South, "DIVE\rCMD: ", 0x80, 0x6f)]
    public void Press_SteeringKey_MovesTheVanishingPoint(SpaceKey key, string text, int vanishX, int vanishY)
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
    public void Press_OtherKey_OnlyCentresTheHeadingWithoutNewText()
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
    public void Press_HyperwarpWithoutFuel_RefusesAndAsksAgain()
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
    public void Hyperwarp_TypedCoordinates_FlyThereAndReportTheDestination()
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
    public void Hyperwarp_ToTheSun_EndsTheFlight()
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
    public void Land_InDeepSpace_IsDenied()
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
    public void Land_AtEarth_SelectsTheEraFamilyAtEraFour()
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
    public void Land_RunsOneMoreStarPassInTheIdleModeWithTheIdleDelay()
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
    public void Land_MovesTheStarsLikeAnIdlePass()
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
    public void Land_WhenTheBlipCounterReachesZeroWithTheSpeakerOff_DrawsTheBlipOfTheExtraPass()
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
    public void Land_AtAPlanet_SelectsThePlanetFamilyWithTheDestinationNumber()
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
    public void Idle_WhileAPromptWaits_MovesTheStarsOnce()
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());
        int frames = flight.Frames;

        // Act.
        flight.Idle();

        // Assert.
        flight.Frames.ShouldBe(frames + 1);
    }

    [Fact]
    public void Press_AfterTheFlightEnded_IsIgnored()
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
