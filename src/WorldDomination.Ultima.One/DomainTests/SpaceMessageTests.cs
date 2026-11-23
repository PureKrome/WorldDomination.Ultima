using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

// SPACE message log, lift-off countdown, refusals and fatal paths (3a4e, 19bd-1a89, 16d3, 350a, 3567 and others).
public sealed class SpaceMessageTests
{
    private const string Countdown = "10..9..8..7..6..5..4..3..2..1";

    [Fact]
    public void Step_NoKeys_CountsTenToOneAtEighteenTicksThenLiftsOff()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        var waits = new List<int>();

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
            waits.Add(liftOff.WaitTicks);
        }

        // Assert.
        waits.ShouldBe([18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 0]);
        liftOff.Lines.ShouldBe(["", Countdown, "Thou hast lifted off!", ""]);
    }

    [Fact]
    public void Step_KeyOnThirdStep_StopsAfterThatStepWithoutWaiting()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        int reads = 0;

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => ++reads == 3 ? (byte)' ' : (byte)0);
        }

        // Assert.
        reads.ShouldBe(3);
        liftOff.Lines.ShouldBe(["", "10..9..8..", "Thou hast lifted off!", ""]);
    }

    [Fact]
    public void Start_AfterLiftOff_KeepsTheCountdownInTheMessageLog()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
        }

        // Act.
        var visit = Start(Departure(), liftOff);

        // Assert.
        visit.MessageLines.ShouldBe(["", Countdown, "Thou hast lifted off!", ""]);
    }

    [Theory]
    [InlineData('A', "Attack?")]
    [InlineData('B', "Board?")]
    [InlineData('C', "Cast?")]
    [InlineData('D', "Drop?")]
    [InlineData('E', "Enter?")]
    [InlineData('G', "Get?")]
    [InlineData('K', "Klimb?")]
    [InlineData('O', "Open?")]
    [InlineData('Q', "Quit?")]
    [InlineData('R', "Ready?")]
    [InlineData('S', "Steal?")]
    [InlineData('T', "Transact?")]
    [InlineData('U', "Unlock?")]
    [InlineData('X', "X-it?")]
    [InlineData('f', "Fire?")]
    [InlineData('F', "Fire?")]
    [InlineData('x', "X-it?")]
    [InlineData('J', "Huh?")]
    [InlineData('1', "Huh?")]
    [InlineData('\r', "Huh?")]
    [InlineData('\u001b', "Huh?")]
    public void FinishPoll_FlightViewRejectedKey_PrintsTheDosRefusal(char key, string expected)
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)key);

        // Assert.
        visit.Message.ShouldBe(expected);
        visit.MessageLines[^2].ShouldBe(expected);
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void FinishPoll_FrontViewRejectedKeys_PrintTheSameRefusals()
    {
        // Arrange.
        var visit = Start(Departure());
        SpaceFlightSessionTests.Poll(visit, (byte)'V');

        // Act.
        FrontPoll(visit, (byte)'Q');
        string quit = visit.Message;
        FrontPoll(visit, 0xc9);

        // Assert.
        visit.IsFrontView.ShouldBeTrue();
        quit.ShouldBe("Quit?");
        visit.Message.ShouldBe("Huh?");
    }

    [Fact]
    public void FinishPoll_SteeringWithFuel_EchoesTheCommandName()
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, 1);
        SpaceFlightSessionTests.Poll(visit, 2);
        SpaceFlightSessionTests.Poll(visit, 3);

        // Assert.
        visit.MessageLines.ShouldBe(["Counter-Clockwise", "Clockwise", "Thrust", ""]);
        visit.Fuel.ShouldBe((short)(321 - 2 - 2 - 5));
    }

    [Fact]
    public void FinishPoll_SteeringWithoutFuel_PrintsTheDriftWarning()
    {
        // Arrange.
        var visit = Start(Departure(fuel: 0));

        // Act.
        SpaceFlightSessionTests.Poll(visit, 4);

        // Assert.
        visit.MessageLines.ShouldBe(["Retro", "No fuel!!", "Wilt thou drift forever?!?", ""]);
        visit.Fuel.ShouldBe((short)0);
    }

    [Fact]
    public void SteerFlight_ThrustWhileBerthed_PrintsCrunchAndDrainedWhenShieldsReachZero()
    {
        // Arrange.
        var session = new SpaceSession(Departure(fuel: 321, shields: 6).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe(["Thrust", "Crunch!", "Thy shield is drained!", ""]);
        session.PendingReturn.ShouldNotBeNull();
    }

    [Fact]
    public void SteerFlight_ThrustWhileBerthedWithShields_PrintsOnlyCrunch()
    {
        // Arrange.
        var session = new SpaceSession(Departure(fuel: 321, shields: 100).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe(["", "Thrust", "Crunch!", ""]);
        session.Shields.ShouldBe((short)70);
        session.PendingReturn.ShouldBeNull();
    }

    [Fact]
    public void ResolveCollision_NearFirstFeature_MeltsAndShowsHpAndFoodAsZero()
    {
        // Arrange.
        var session = new SpaceSession(Departure().Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(150, 80, SpaceHeading.Left);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe("Thy ship melts near the star!");
        session.PendingReturn.ShouldNotBeNull();
        session.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
    }

    [Fact]
    public void ResolveCollision_Ordinary_PrintsCrunchDamagesAndBounces()
    {
        // Arrange.
        var session = new SpaceSession(Departure(shields: 400).Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(250, 20, SpaceHeading.Left);
        session.SteerFlight(3, atBerth: false);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe("Crunch!");
        session.Shields.ShouldBe((short)(400 - 105));
        session.Flight.VelocityX.ShouldBe(1);
        session.PendingReturn.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, "Thou hast landed safely!", null)]
    [InlineData(2, "Only space shuttles are heat", "shielded for landings!")]
    public void ResolveEarthApproach_PrintsTheLandingOrHeatShieldText(int ship, string first, string? second)
    {
        // Arrange.
        var session = new SpaceSession(Departure().Departure) { ShipType = ship };

        // Act.
        session.ResolveEarthApproach(3, 3, 84, 51, overlap: true);

        // Assert.
        if (second is null)
        {
            session.Log.Lines.ShouldBe(["", "", first, ""]);
        }
        else
        {
            session.Log.Lines.ShouldBe(["", first, second, ""]);
        }
    }

    [Theory]
    [InlineData(654, "")]
    [InlineData(321, "Thy shield is drained!")]
    public void TakeEnemyHit_PrintsHitThenDrainedOnlyWhenShieldsAreGone(short shields, string drained)
    {
        // Arrange.
        var session = new SpaceSession(Departure(shields: shields).Departure);

        // Act.
        session.TakeEnemyHit();

        // Assert.
        session.Log.Lines[^2].ShouldBe(drained.Length == 0 ? "You've been hit!" : drained);
        session.Log.Lines.ShouldContain("You've been hit!");
        (session.PendingReturn is not null).ShouldBe(drained.Length != 0);
    }

    [Theory]
    [InlineData(19, (int)SpaceShot.Ace, false)]
    [InlineData(20, (int)SpaceShot.Hit, true)]
    [InlineData(25, (int)SpaceShot.Hit, true)]
    public void Fire_Hit_PrintsHitAndStillAceOnlyAboveTwentyKills(int kills, int expected, bool stillAce)
    {
        // Arrange.
        byte[] record = Departure().Record;
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0xa6), (short)kills);
        var session = new SpaceSession(new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))))
        {
            FrontView = true,
            Enemies = 2
        };

        // Act.
        var shot = session.Fire(5, 5, new(3, 5, 21, 17));

        // Assert.
        shot.ShouldBe((SpaceShot)expected);
        session.Log.Lines.Contains("Hit!!!").ShouldBeTrue();
        session.Log.Lines.Contains("Thou art still a Space ace!").ShouldBe(stillAce);
    }

    [Fact]
    public void ServiceAtStation_PoorArmor_PrintsWelcomeAndVacuumLinesBeforeDying()
    {
        // Arrange.
        byte[] record = Departure().Record;
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x2e), 3);
        var session = new SpaceSession(new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))));

        // Act.
        bool serviced = session.ServiceAtStation();

        // Assert.
        serviced.ShouldBeFalse();
        session.Log.Lines.ShouldBe(["Docked!  Welcome to base!", "The spacedoors open, exposing", "thee to a complete vacuum!", ""]);
        session.FatalReadout.ShouldNotBeNull();
    }

    [Fact]
    public void FinishPoll_DockingWithoutCoins_WaitsExactlyFifteenHundredPollsThenEndsTheLine()
    {
        // Arrange.
        var visit = Start(Departure(coins: 499), berth: true);
        SpaceFlightSessionTests.Poll(visit, 3);
        int guard = 0;
        while (visit.PollTicks != 3 && guard++ < 60)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        // Act.
        int waiting = 0;
        string beforeEnd = string.Empty;
        while (visit.PollTicks == 3 && waiting < 2000)
        {
            waiting++;
            beforeEnd = string.Join('|', visit.MessageLines);
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        // Assert.
        waiting.ShouldBe(1500);
        beforeEnd.ShouldEndWith("refuel thy ship without|the 500p docking fee.");
        visit.MessageLines.ShouldBe(["Sorry, but thou canst not", "refuel thy ship without", "the 500p docking fee.", ""]);
        visit.PollTicks.ShouldBe(SpaceFlightSession.TimerTicksPerPoll);
    }

    [Fact]
    public void FinishPoll_DockingWithShipChoice_RepromptsAfterTimeoutAndNamesTheChosenSide()
    {
        // Arrange.
        var visit = Start(Departure(), berth: true);
        SpaceFlightSessionTests.Poll(visit, 3);
        int guard = 0;
        while (visit.PollTicks != 3 && guard++ < 60)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        // Act.
        string prompt = visit.Message;
        for (int i = 0; i < 1500; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        string afterTimeout = string.Join('|', visit.MessageLines);
        SpaceFlightSessionTests.Poll(visit, 3);
        string notAvailable = string.Join('|', visit.MessageLines);
        SpaceFlightSessionTests.Poll(visit, 1);

        // Assert.
        prompt.ShouldBe("Choose thy ship: ");
        afterTimeout.ShouldEndWith("Choose thy ship: |Choose thy ship: ");
        notAvailable.ShouldContain("That port is not available.");
        visit.MessageLines.ShouldContain("Thou art in the left ship.");
        visit.PollTicks.ShouldBe(SpaceFlightSession.TimerTicksPerPoll);
    }

    [Theory]
    [InlineData(0, "   0", true)]
    [InlineData(-5, "   0", true)]
    [InlineData(99, "  99", true)]
    [InlineData(100, " 100", false)]
    [InlineData(9999, "9999", false)]
    [InlineData(short.MaxValue, "9999", false)]
    public void Of_ClampsToFourColumnsAndFlagsLowValues(short value, string text, bool low)
    {
        // Act.
        var readout = SpaceReadout.Of(value);

        // Assert.
        readout.ShouldBe(new(text, low));
    }

    private static void FrontPoll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, () => { });
    }

    private static SpaceFlightSession Start(FlightSetup setup, SpaceLiftOff? liftOff = null, bool berth = false) =>
        SpaceFlightSession.Start(
            setup.Departure,
            () => SpaceFlightFixture.Assets(setup.Departure.Transfer.Handoff.Adapter, berth),
            out _,
            liftOff: liftOff).ShouldNotBeNull();

    private static FlightSetup Departure(short fuel = 321, short shields = 654, short coins = 500)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x24, coins);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x2e, 4);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x36, 39);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return new(new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(bytes))), bytes);
    }

    private sealed record FlightSetup(OutSpaceDeparture Departure, byte[] Record);
}
