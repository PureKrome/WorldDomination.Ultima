using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

// SPACE message log, lift-off countdown, refusals and fatal paths (3a4e, 19bd-1a89, 16d3, 350a, 3567 and others).
public sealed class SpaceMessageTests
{
    private static string Countdown => string.Concat(Enumerable.Range(1, 10).Reverse().Select(n => n + (n == 1 ? string.Empty : Text(SpaceTexts.CountdownDots))));

    private static string Text(int offset) => SpaceFlightFixture.Text(offset);

    [Fact]
    public void Step_NoKeys_CountsTenToOneAtEighteenTicksThenLiftsOff()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff(SpaceFlightFixture.Cga());
        var waits = new List<int>();

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
            waits.Add(liftOff.WaitTicks);
        }

        // Assert.
        waits.ShouldBe([18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 0]);
        liftOff.Lines.ShouldBe(["", Countdown, Text(SpaceTexts.LiftedOff), ""]);
    }

    [Fact]
    public void Step_KeyOnThirdStep_StopsAfterThatStepWithoutWaiting()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff(SpaceFlightFixture.Cga());
        int reads = 0;

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => ++reads == 3 ? (byte)' ' : (byte)0);
        }

        // Assert.
        reads.ShouldBe(3);
        liftOff.Lines.ShouldBe(["", "10" + Text(SpaceTexts.CountdownDots) + "9" + Text(SpaceTexts.CountdownDots) + "8" + Text(SpaceTexts.CountdownDots), Text(SpaceTexts.LiftedOff), ""]);
    }

    [Fact]
    public void Start_AfterLiftOff_KeepsTheCountdownInTheMessageLog()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff(SpaceFlightFixture.Cga());
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
        }

        // Act.
        var visit = Start(Departure(), liftOff);

        // Assert.
        visit.MessageLines.ShouldBe(["", Countdown, Text(SpaceTexts.LiftedOff), ""]);
    }

    [Theory]
    [InlineData('A', 0xc26)]
    [InlineData('B', 0xc2e)]
    [InlineData('C', 0xc35)]
    [InlineData('D', 0xc3b)]
    [InlineData('E', 0xc41)]
    [InlineData('G', 0xc48)]
    [InlineData('K', 0xc4d)]
    [InlineData('O', 0xc54)]
    [InlineData('Q', 0xc5a)]
    [InlineData('R', 0xc60)]
    [InlineData('S', 0xc67)]
    [InlineData('T', 0xc6e)]
    [InlineData('U', 0xc78)]
    [InlineData('X', 0xc80)]
    [InlineData('f', 0xbc4)]
    [InlineData('F', 0xbc4)]
    [InlineData('x', 0xc80)]
    [InlineData('J', 0xb31)]
    [InlineData('1', 0xb31)]
    [InlineData('\r', 0xb31)]
    [InlineData('\u001b', 0xb31)]
    public void FinishPoll_FlightViewRejectedKey_PrintsTheDosRefusal(char key, int offset)
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)key);

        // Assert.
        string expected = SpaceFlightFixture.Text(offset);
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
        quit.ShouldBe(SpaceFlightFixture.Text(0xc5a));
        visit.Message.ShouldBe(SpaceFlightFixture.Text(0xb31));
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
        visit.MessageLines.ShouldBe([Text(0x19b), Text(0x1ad), Text(0x1b7), ""]);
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
        visit.MessageLines.ShouldBe([Text(0x1be), Text(SpaceTexts.NoFuel), Text(SpaceTexts.DriftForever), ""]);
        visit.Fuel.ShouldBe((short)0);
    }

    [Fact]
    public void SteerFlight_ThrustWhileBerthed_PrintsCrunchAndDrainedWhenShieldsReachZero()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(fuel: 321, shields: 6).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe([Text(0x1b7), Text(SpaceTexts.Crunch), Text(SpaceTexts.ShieldDrained), ""]);
        session.PendingReturn.ShouldNotBeNull();
    }

    [Fact]
    public void SteerFlight_ThrustWhileBerthedWithShields_PrintsOnlyCrunch()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(fuel: 321, shields: 100).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe(["", Text(0x1b7), Text(SpaceTexts.Crunch), ""]);
        session.Shields.ShouldBe((short)70);
        session.PendingReturn.ShouldBeNull();
    }

    [Fact]
    public void ResolveCollision_NearFirstFeature_MeltsAndShowsHpAndFoodAsZero()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure().Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(150, 80, SpaceHeading.Left);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe(Text(SpaceTexts.StarMelt));
        session.PendingReturn.ShouldNotBeNull();
        session.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
    }

    [Fact]
    public void ResolveCollision_Ordinary_PrintsCrunchDamagesAndBounces()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(shields: 400).Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(250, 20, SpaceHeading.Left);
        session.SteerFlight(3, atBerth: false);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe(Text(SpaceTexts.Crunch));
        session.Shields.ShouldBe((short)(400 - 105));
        session.Flight.VelocityX.ShouldBe(1);
        session.PendingReturn.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, SpaceTexts.LandedSafely, 0)]
    [InlineData(2, SpaceTexts.ShuttlesOnly, SpaceTexts.ShuttlesOnlyNext)]
    public void ResolveEarthApproach_PrintsTheLandingOrHeatShieldText(int ship, int firstOffset, int secondOffset)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure().Departure) { ShipType = ship };

        // Act.
        session.ResolveEarthApproach(3, 3, 84, 51, overlap: true);

        // Assert.
        string first = Text(firstOffset), second = Text(secondOffset);
        if (secondOffset == 0)
        {
            session.Log.Lines.ShouldBe(["", "", first, ""]);
        }
        else
        {
            session.Log.Lines.ShouldBe(["", first, second, ""]);
        }
    }

    [Theory]
    [InlineData(654, false)]
    [InlineData(321, true)]
    public void TakeEnemyHit_PrintsHitThenDrainedOnlyWhenShieldsAreGone(short shields, bool fatal)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(shields: shields).Departure);

        // Act.
        session.TakeEnemyHit();

        // Assert.
        session.Log.Lines[^2].ShouldBe(Text(fatal ? SpaceTexts.ShieldDrained : SpaceTexts.YouveBeenHit));
        session.Log.Lines.ShouldContain(Text(SpaceTexts.YouveBeenHit));
        (session.PendingReturn is not null).ShouldBe(fatal);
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
        var session = new SpaceSession(SpaceFlightFixture.Cga(), new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))))
        {
            FrontView = true,
            Enemies = 2
        };

        // Act.
        var shot = session.Fire(5, 5, new(3, 5, 21, 17));

        // Assert.
        shot.ShouldBe((SpaceShot)expected);
        session.Log.Lines.Contains(Text(SpaceTexts.Hit)).ShouldBeTrue();
        session.Log.Lines.Contains(Text(SpaceTexts.StillAce)).ShouldBe(stillAce);
    }

    [Fact]
    public void ServiceAtStation_PoorArmor_PrintsWelcomeAndVacuumLinesBeforeDying()
    {
        // Arrange.
        byte[] record = Departure().Record;
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x2e), 3);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))));

        // Act.
        bool serviced = session.ServiceAtStation();

        // Assert.
        serviced.ShouldBeFalse();
        session.Log.Lines.ShouldBe([Text(SpaceTexts.Docked), Text(SpaceTexts.VacuumFirst), Text(SpaceTexts.VacuumNext), ""]);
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
        beforeEnd.ShouldEndWith(Text(SpaceTexts.NoFeeSecond) + "|" + Text(SpaceTexts.NoFeeThird));
        visit.MessageLines.ShouldBe([Text(SpaceTexts.NoFeeFirst), Text(SpaceTexts.NoFeeSecond), Text(SpaceTexts.NoFeeThird), ""]);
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
        prompt.ShouldBe(Text(SpaceTexts.ChooseShip));
        afterTimeout.ShouldEndWith(Text(SpaceTexts.ChooseShip) + "|" + Text(SpaceTexts.ChooseShip));
        notAvailable.ShouldContain(Text(SpaceTexts.PortUnavailable));
        visit.MessageLines.ShouldContain(Text(SpaceTexts.InThe) + Text(0xe02) + Text(SpaceTexts.ShipSuffix));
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

    [Fact]
    public void SetColumn_ThenPrintLine_OverwritesFromThatColumn()
    {
        // Arrange.
        var log = new SpaceMessageLog();
        log.Print("abcdef");

        // Act.
        log.SetColumn(3);
        log.PrintLine("XY");

        // Assert.
        log.Lines.ShouldBe(["", "", "abXYef", ""]);
        log.Last.ShouldBe("abXYef");
    }

    [Fact]
    public void FinishPoll_FlightViewToggleAndSound_PrintTheViewAndNoiseTexts()
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'N');
        string noise = visit.MessageLines[^2];
        SpaceFlightSessionTests.Poll(visit, (byte)'V');

        // Assert.
        noise.ShouldBe(Text(SpaceTexts.Noise) + Text(SpaceTexts.NoiseOn));
        visit.MessageLines[^2].ShouldBe(Text(SpaceTexts.View));
    }

    [Fact]
    public void FinishPoll_FlightViewHyperjump_PrintsTheFrontViewRefusal()
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'H');

        // Assert.
        visit.MessageLines.ShouldBe(
            [Text(SpaceTexts.HyperJump), Text(SpaceTexts.HyperJumpFront), Text(SpaceTexts.HyperJumpFrontNext), string.Empty]);
    }

    [Fact]
    public void FinishPoll_FrontViewSpeedAimAndPass_PrintTheirTexts()
    {
        // Arrange.
        var visit = Start(Departure());
        SpaceFlightSessionTests.Poll(visit, (byte)'V');

        // Act.
        FrontPoll(visit, (byte)'3');
        string speed = visit.MessageLines[^2];
        FrontPoll(visit, 1);
        string aim = visit.MessageLines[^2];
        FrontPoll(visit, (byte)' ');

        // Assert.
        speed.ShouldBe(Text(SpaceTexts.Speed) + "3");
        aim.ShouldBe(Text(0x1ce));
        visit.Message.ShouldBe(Text(SpaceTexts.Center));
    }

    [Fact]
    public void FinishPoll_FrontViewScan_PrintsTheScanTextAndEndsTheLineOnAKey()
    {
        // Arrange.
        var visit = Start(Departure());

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'I');
        string whileScanning = visit.MessageLines[^1];
        visit.PollScan(() => (byte)' ', blinkElapsed: false);

        // Assert.
        whileScanning.ShouldBe(Text(SpaceTexts.Scan));
        visit.MessageLines[^2].ShouldBe(Text(SpaceTexts.Scan));
        visit.ScanTitle.ShouldBe((5, 4, Text(SpaceTexts.ScanTitle)));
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
