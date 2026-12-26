using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H7 (#300): the game speed on row 24 of the rocket flight screen.
public sealed partial class GameSessionTests
{
    private const int SpeedRow = 24;

    [Fact]
    public void Speed_SwitchOff_FlightFrameIsByteIdenticalAndRowIsEmpty()
    {
        // Arrange: the same flight with the extra on and off, after the same slowing.
        var off = InOrbit();
        _extras = new GameEnhancements { ShowSpeed = true };
        var on = InOrbit();

        // Act.
        PressAndAdvance(off, BiosKeys.CtrlLeft);

        // Assert.
        off.TextRow(SpeedRow).Trim().ShouldBeEmpty();
        on.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 27");
    }

    [Fact]
    public void Speed_SwitchOn_FollowsCtrlLeftAndCtrlRight()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act and assert: 0xff reads as the fastest; 0x2ff and 0x4ff are still delay free; 0x6ff is the first delay.
        for (int i = 0; i < 3; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 26");
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 25");
        PressAndAdvance(session, BiosKeys.CtrlRight);
        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 26");
    }

    [Fact]
    public void Speed_SwitchOn_DoesNotChangeTheFlightPanelOrTheTextWindow()
    {
        // Arrange.
        var plain = InOrbit();
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Assert.
        FlightWindow(session).ShouldBe(FlightWindow(plain));
        Status(session).ShouldBe(Status(plain));
    }

    [Fact]
    public void Speed_SwitchOn_IsClearedWhenTheFlightEnds()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();
        AddEarth(tile: 0x08);
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        session.TextRow(SpeedRow).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Speed_SwitchOn_IsNotShownOnTheWorldScreen()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Assert.
        session.TextRow(SpeedRow).Trim().ShouldBeEmpty();
    }

    private static string SpeedText(GameSession session) => session.TextRow(SpeedRow).TrimEnd();

    private const string SpeedRowStart = "                              ";

    [Fact]
    public void Speed_OnTheWorldScreen_ShowsAfterAPressForThreeSecondsThenGoes()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act and assert: 0xff is the fastest, and the press is refused for Ctrl+Right, but still shows the speed.
        PressAndAdvance(session, BiosKeys.CtrlRight);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 150);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 60);
        SpeedText(session).ShouldBeEmpty();
    }

    [Fact]
    public void Speed_OnTheWorldScreen_FollowsEachPressAndRestartsTheThreeSeconds()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act.
        for (int i = 0; i < 4; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        Run(session, 150);
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, 150);

        // Assert: 0xff + 5 * 0x200 = 0xaff.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 24");
    }

    [Fact]
    public void Speed_OnTheWorldScreen_TakesPriorityOverTheTimePeriodAndGivesItBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true, ShowTimePeriod = true };
        var session = StartedOn(SignTile);
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");

        // Act and assert.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 200);
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");
    }

    [Fact]
    public void Speed_SwitchOff_PressesChangeNothingOnTheFrame()
    {
        // Arrange: the same world with and without the speed keys pressed (the speed word itself is not on the frame).
        var untouched = StartedWorld();
        var pressed = StartedWorld();

        // Act.
        PressAndAdvance(pressed, BiosKeys.CtrlRight);
        Run(pressed, 5);
        Run(untouched, 8);

        // Assert.
        pressed.Pixels.ShouldBe(untouched.Pixels);
        SpeedText(pressed).ShouldBeEmpty();
    }

    [Fact]
    public void Speed_InADungeon_ShowsAfterAPress()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedOn(DungeonTile);
        AddDungeon(5);
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Speed_InThePlane_ShowsAfterAPress()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, 4);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Speed_InTheRocket_StaysAllTheTimeAndIsNotCutAtThreeSeconds()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act.
        Run(session, 400);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    private static void PressCtrlS(GameSession session) => PressAndAdvance(session, BiosKeys.CtrlS);

    [Fact]
    public void Sound_SwitchOn_CtrlSShowsTheNewStateForThreeSecondsAndTheLaterMessageWins()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        session.SoundOff.ShouldBeTrue();
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND ON");
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        PressCtrlS(session);
        Run(session, 150);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 60);
        SpeedText(session).ShouldBeEmpty();
    }

    [Fact]
    public void Sound_SwitchOn_TakesPriorityOverTheTimePeriodAndGivesItBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true, ShowTimePeriod = true };
        var session = StartedOn(SignTile);

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 200);
        SpeedText(session).ShouldBe(SpeedRowStart + "?");
    }

    [Fact]
    public void Sound_InTheRocket_ShowsThenTheSpeedComesBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 200);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Sound_SwitchOff_CtrlSChangesNothingOnTheFrame()
    {
        // Arrange.
        var untouched = StartedWorld();
        var pressed = StartedWorld();

        // Act.
        PressCtrlS(pressed);
        Run(pressed, 5);
        Run(untouched, 8);

        // Assert.
        pressed.Pixels.ShouldBe(untouched.Pixels);
    }
}
