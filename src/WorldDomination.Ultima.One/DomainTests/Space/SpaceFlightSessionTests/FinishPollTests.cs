using WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFlightSessionFixture;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class FinishPollTests
{
    [Fact]
    public void FinishPoll_GivenAnEmptyKeyboard_ShouldSupplyPassOnlyOnPoll1500()
    {
        // Arrange.
        var visit = SpaceFlightSessionFixture.Start(SpaceFlightSessionFixture.Departure(VideoAdapter.Cga));

        // Act.
        for (int i = 0; i < 1499; i++)
        {
            Poll(visit, 0);
        }

        string beforeTimeout = visit.Message;
        Poll(visit, 0);
        string atTimeout = visit.Message;
        Poll(visit, 0x1b);

        // Assert.
        beforeTimeout.ShouldBeEmpty();
        atTimeout.ShouldBe(SpaceTexts.Pass);
        visit.PendingReturn.ShouldBeNull();
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void FinishPoll_GivenEmptyFuel_ShouldNotChangeTheView()
    {
        var visit = SpaceFrontViewFixture.Start(fuel: 0);
        visit.IsFrontView.ShouldBeFalse();
        visit.Message.ShouldBe(SpaceTexts.NotEnoughFuel);
    }

    [Fact]
    public void FinishPoll_GivenTheStatsKey_ShouldDrawTheDecorBarAndKeepItAfterTheViewRedraw()
    {
        // Arrange.
        var visit = SpaceFurnitureFixture.Start(654, 321);
        var pixels = new byte[SpaceFlightSession.PixelCount];

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'Z');
        visit.CopyPixels(pixels);
        byte fill = pixels[155 * 320 + 100], top = pixels[152 * 320 + 100], bottom = pixels[159 * 320 + 100];
        byte outside = pixels[155 * 320 + 79], below = pixels[160 * 320 + 100];
        visit.PollStats(() => (byte)' ');
        visit.CopyPixels(pixels);

        // Assert.
        (fill, top, bottom).ShouldBe(((byte)2, (byte)3, (byte)3));
        (outside, below).ShouldBe(((byte)0, (byte)0));
        pixels[155 * 320 + 100].ShouldBe((byte)2);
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
    public void FinishPoll_GivenARejectedKeyInTheFlightView_ShouldPrintTheDosRefusal(char key, string expected)
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)key);

        // Assert.
        visit.Message.ShouldBe(expected);
        visit.MessageLines[^2].ShouldBe(expected);
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void FinishPoll_GivenRejectedKeysInTheFrontView_ShouldPrintTheSameRefusals()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');

        // Act.
        SpaceMessageFixture.FrontPoll(visit, (byte)'Q');
        string quit = visit.Message;
        SpaceMessageFixture.FrontPoll(visit, 0xc9);

        // Assert.
        visit.IsFrontView.ShouldBeTrue();
        quit.ShouldBe("Quit?");
        visit.Message.ShouldBe(SpaceTexts.Huh);
    }

    [Fact]
    public void FinishPoll_GivenSteeringWithFuel_ShouldEchoTheCommandName()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());

        // Act.
        SpaceFlightSessionFixture.Poll(visit, 1);
        SpaceFlightSessionFixture.Poll(visit, 2);
        SpaceFlightSessionFixture.Poll(visit, 3);

        // Assert.
        visit.MessageLines.ShouldBe([SpaceTexts.SteerNames[1], SpaceTexts.SteerNames[2], SpaceTexts.SteerNames[3], ""]);
        visit.Fuel.ShouldBe((short)(321 - 2 - 2 - 5));
    }

    [Fact]
    public void FinishPoll_GivenSteeringWithoutFuel_ShouldPrintTheDriftWarning()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure(fuel: 0));

        // Act.
        SpaceFlightSessionFixture.Poll(visit, 4);

        // Assert.
        visit.MessageLines.ShouldBe([SpaceTexts.SteerNames[4], SpaceTexts.NoFuel, SpaceTexts.DriftForever, ""]);
        visit.Fuel.ShouldBe((short)0);
    }

    [Fact]
    public void FinishPoll_GivenDockingWithoutCoins_ShouldWaitExactlyFifteenHundredPollsThenEndTheLine()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure(coins: 499));
        SpaceFlightSessionFixture.FlyToBerth(visit);
        int guard = 0;
        while (visit.PollTicks != 3 && guard++ < 60)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Act.
        int waiting = 0;
        string beforeEnd = string.Empty;
        while (visit.PollTicks == 3 && waiting < 2000)
        {
            waiting++;
            beforeEnd = string.Join('|', visit.MessageLines);
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Assert.
        waiting.ShouldBe(1500);
        beforeEnd.ShouldEndWith(SpaceTexts.NoFeeSecond + "|" + SpaceTexts.NoFeeThird);
        visit.MessageLines.ShouldBe([SpaceTexts.NoFeeFirst, SpaceTexts.NoFeeSecond, SpaceTexts.NoFeeThird, ""]);
        visit.PollTicks.ShouldBe(SpaceFlightSession.TimerTicksPerPoll);
        visit.StatusCells.ShouldNotContain(cell => cell.Row == 24); // 63f9 runs only on the paid path.
    }

    [Fact]
    public void FinishPoll_GivenPaidDockingWithAShipChoice_ShouldShowTheCoinsOnlyOnceAShipIsChosen()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure(coins: 1234));
        bool shownBeforeDocking = visit.StatusCells.Any(cell => cell.Row == 24);
        SpaceFlightSessionFixture.FlyToBerth(visit);
        int guard = 0;
        while (visit.PollTicks != 3 && guard++ < 60)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Act.
        bool shownWhileChoosing = visit.StatusCells.Any(cell => cell.Row == 24);
        SpaceFlightSessionFixture.Poll(visit, 1);

        // Assert.
        shownBeforeDocking.ShouldBeFalse();
        shownWhileChoosing.ShouldBeFalse();
        visit.StatusCells.ShouldContain(new SpaceTextCell(36, 24, " 734", SpaceTextColor.Normal));
    }

    [Fact]
    public void FinishPoll_GivenDockingWithAShipChoice_ShouldRepromptAfterTimeoutAndNameTheChosenSide()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());
        SpaceFlightSessionFixture.FlyToBerth(visit);
        int guard = 0;
        while (visit.PollTicks != 3 && guard++ < 60)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Act.
        string prompt = visit.Message;
        for (int i = 0; i < 1500; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        string afterTimeout = string.Join('|', visit.MessageLines);
        SpaceFlightSessionFixture.Poll(visit, 3);
        string notAvailable = string.Join('|', visit.MessageLines);
        SpaceFlightSessionFixture.Poll(visit, 1);

        // Assert.
        prompt.ShouldBe(SpaceTexts.ChooseShip);
        afterTimeout.ShouldEndWith(SpaceTexts.ChooseShip + "|" + SpaceTexts.ChooseShip);
        notAvailable.ShouldContain(SpaceTexts.PortUnavailable);
        visit.MessageLines.ShouldContain(SpaceTexts.InThe + SpaceTexts.BerthSides[0] + SpaceTexts.ShipSuffix);
        visit.PollTicks.ShouldBe(SpaceFlightSession.TimerTicksPerPoll);
    }

    [Fact]
    public void FinishPoll_GivenTheFlightViewToggleAndSound_ShouldPrintTheViewAndNoiseTexts()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'N');
        string noise = visit.MessageLines[^2];
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');

        // Assert.
        noise.ShouldBe(SpaceTexts.Noise + SpaceTexts.NoiseOn);
        visit.MessageLines[^2].ShouldBe(SpaceTexts.View);
    }

    [Fact]
    public void FinishPoll_GivenHyperjumpInTheFlightView_ShouldPrintTheFrontViewRefusal()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'H');

        // Assert.
        visit.MessageLines.ShouldBe(
            [SpaceTexts.HyperJump + SpaceTexts.EmptyRefusal, SpaceTexts.HyperJumpFront, SpaceTexts.HyperJumpFrontNext, string.Empty]);
    }

    [Fact]
    public void FinishPoll_GivenFrontViewSpeedAimAndPass_ShouldPrintTheirTexts()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');

        // Act.
        SpaceMessageFixture.FrontPoll(visit, (byte)'3');
        string speed = visit.MessageLines[^2];
        SpaceMessageFixture.FrontPoll(visit, 1);
        string aim = visit.MessageLines[^2];
        SpaceMessageFixture.FrontPoll(visit, (byte)' ');

        // Assert.
        speed.ShouldBe(SpaceTexts.Speed + "3");
        aim.ShouldBe(SpaceTexts.AimNames[1]);
        visit.Message.ShouldBe(SpaceTexts.Center);
    }

    [Fact]
    public void FinishPoll_GivenFrontViewScan_ShouldPrintTheScanTextAndEndTheLineOnAKey()
    {
        // Arrange.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure());

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'I');
        string whileScanning = visit.MessageLines[^1];
        visit.PollScan(() => (byte)' ', blinkElapsed: false);

        // Assert.
        whileScanning.ShouldBe(SpaceTexts.Scan);
        visit.MessageLines[^2].ShouldBe(SpaceTexts.Scan);
        visit.ScanTitle.ShouldBe((5, 4, SpaceTexts.ScanTitle));
    }

    [Theory]
    [InlineData('A', 1)]
    [InlineData('Z', 0)]
    [InlineData('F', 1)]
    [InlineData('?', 1)]
    public void FinishPoll_GivenARefusedOrUnknownKeyWithSoundOn_ShouldRequestTheErrorBeep(char key, int expectedBeeps)
    {
        // Arrange.
        var visit = SpaceSoundFixture.Start(sound: 1);
        visit.TakeSounds();

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)key);

        // Assert.
        visit.TakeSounds().ShouldBe(Enumerable.Repeat(Error, expectedBeeps));
    }

    [Fact]
    public void FinishPoll_GivenARefusedKeyWithSoundOff_ShouldRequestNothing()
    {
        // Arrange.
        var visit = SpaceSoundFixture.Start(sound: 0);

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'A');

        // Assert.
        visit.TakeSounds().ShouldBeEmpty();
    }
}
