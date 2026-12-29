using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The wait at the prompt on the host: the moving water and the idle PASS (docs/ultima2/exe/ULTIMAII-idle.md).</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Advance_AtThePromptWithoutAKey_PassesAfterSixtyFourRedraws()
    {
        // Arrange.
        var session = StartedWorld();
        byte[] food = session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)];
        double pass = LandIdlePassMicroseconds(session.Speed);

        // Act.
        Wait(session, pass - 100_000);
        string[] early = Window(session);
        Wait(session, 200_000);

        // Assert.
        early.ShouldNotContain("CMD: PASS");
        Window(session).ShouldContain("CMD: PASS");
        session.World.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldNotBe(food);
    }

    [Fact]
    public void Advance_WithWaterInView_RotatesItOnScreen()
    {
        // Arrange: water just north of the start.
        var session = StartedWorld();
        session.World!.Map.SetTile(20, 19, WaterTile);
        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = WaterCell(session);
        double pass = IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(2);

        // Act: a rotation is seen one pass later, and water has four pictures.
        Wait(session, 2 * pass);
        int[] after = WaterCell(session);

        // Assert.
        after.ShouldNotBe(before);
    }

    [Fact]
    public void Advance_AtThePromptInThePlane_SoundsTheEngineEveryPass()
    {
        // Arrange.
        var session = InThePlane();
        var heard = Listen(session);

        // Act: three passes and a little.
        Wait(session, 4 * (IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(1)));

        // Assert.
        heard.Count.ShouldBeGreaterThanOrEqualTo(3);
        heard.ShouldAllBe(action => action.SequenceEqual(new[] { "Sequence5ec7" }));
    }

    [Theory]
    [InlineData('Z')]
    [InlineData('V')]
    public void Press_AKeyAfterZOrV_WhenTheTurnKills_ShowsTheMapAgain(char command)
    {
        // Arrange: a helm, one hit point, and a monster beside the player that hits (0x00) without a special (0xff).
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff), edit: bytes =>
        {
            bytes[Helm] = 1;
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x01;
        });
        var world = session.World!;
        (world.Monsters[0, 4], world.Monsters[1, 4], world.Monsters[2, 4], world.Monsters[3, 4]) = (21, 20, 0x10, 0x30);
        int[] map = ViewArea(session);
        PressAndAdvance(session, BiosKeys.Character(command));

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewArea(session).ShouldBe(map);
    }

    [Fact]
    public void Press_KOutOfADungeon_WhenTheTurnKills_ShowsTheWorldMap()
    {
        // Arrange: one hit point, a ladder up under the player on level 0, and a monster waiting on the world map beside the entrance. The E turn takes 62 bytes;
        // then no special (0xff), a hit (0x00).
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 1), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes =>
        {
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x01;
        });
        SetCell(session, 5, 5, LadderUp);
        var monsters = _store.Files[MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Monsters];
        (monsters[4], monsters[32 + 4], monsters[64 + 4], monsters[96 + 4]) = (21, 20, 0x10, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_AKey_RedrawsTheViewAtTheEndOfTheTurn()
    {
        // Arrange: a new tile on the map, not yet drawn.
        var session = StartedWorld();
        session.World!.Map.SetTile(21, 20, 0x30);
        int[] before = ViewArea(session);

        // Act: only the frame that reads the key; more frames would let the idle loop draw the view.
        session.Press(BiosKeys.Character(' '));
        session.Advance(Frame);

        // Assert.
        ViewArea(session).ShouldNotBe(before);
    }

    [Fact]
    public void Press_AKey_WhenTheMonsterLoopKills_DoesNotRedrawTheView()
    {
        // Arrange: no hundred hit points to lose, Minax within reach in a village, and a new tile on the map, not yet drawn.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x50;
        });
        var world = session.World!;
        (world.Monsters[0, 4], world.Monsters[1, 4], world.Monsters[2, 4], world.Monsters[3, 4]) = ((byte)(world.X + 1), world.Y, 0x10, 0x40);
        world.Map.SetTile((byte)(world.X + 2), world.Y, 0x30);
        int[] before = ViewArea(session);

        // Act.
        session.Press(BiosKeys.Character(' '));
        session.Advance(Frame);
        Wait(session, 2_000_000); // Minax's strike flashes the disc on the player while its tone lasts (0fb2-0fb8).

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewArea(session).ShouldBe(before);
    }

    [Fact]
    public void Advance_AtThePromptInThePlaneWithTheSoundOff_DoesNotWaitForTheEngine()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.CtrlS);
        double land = LandIdlePassMicroseconds(session.Speed);

        // Act: the wait that ends it on foot.
        Wait(session, land + 200_000);

        // Assert.
        session.SoundOff.ShouldBeTrue();
        Window(session).ShouldContain("CMD: PASS");
    }

    [Fact]
    public void Press_LInOrbit_DrawsTheViewOfTheTouchdownWalk()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);

        // Assert.
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Advance_TheEnding_RedrawsItsPassesAndThenItsScroll()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var ending = _store.Files["MAPX30"];
        for (int cell = 0; cell < 64 * 64; cell++)
        {
            ending[cell] = (byte)(cell / 64 % 2 == 0 ? 0x30 : 0x08); // Stripes, so that the scroll can be seen.
        }

        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        int[] start = ViewArea(session);

        // Act.
        Wait(session, 8_000_000);
        int[] stamped = ViewArea(session);
        FinishEnding(session);
        int[] closed = ViewArea(session);
        Wait(session, 3_000_000);

        // Assert.
        stamped.ShouldNotBe(start);
        ViewArea(session).ShouldNotBe(closed);
    }

    [Fact]
    public void Press_LInThePlane_RedrawsTheViewEveryRound()
    {
        // Arrange: stripes, so that every cell flown changes the picture.
        var session = InThePlane();
        for (byte x = 0; x < 64; x++)
        {
            session.World!.Map.SetTile(x, 16, 0x30);
        }

        session.World!.RefreshView();
        PressAndAdvance(session, BiosKeys.Character('L'));
        int[] before = ViewArea(session);

        // Act.
        Run(session, RoundFrames * 3);

        // Assert.
        ViewArea(session).ShouldNotBe(before);
    }

    [Fact]
    public void Press_LOverWater_KeepsItsPictureStillInFlight()
    {
        // Arrange: water all round, drawn, and rotated once by the prompt since.
        var session = InThePlane();
        var world = session.World!;
        for (byte y = 0; y < 64; y++)
        {
            for (byte x = 0; x < 64; x++)
            {
                world.Map.SetTile(x, y, WaterTile);
            }
        }

        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = WaterCell(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert.
        WaterCell(session).ShouldBe(before);
    }

    [Fact]
    public void Advance_AtThePromptInThePlane_WaitsForTheEngineSoundOfEachPass()
    {
        // Arrange.
        var session = InThePlane();
        double land = LandIdlePassMicroseconds(session.Speed);

        // Act: the wait that would end it on foot.
        Wait(session, land + 200_000);
        string[] early = Window(session);
        Wait(session, 900_000);

        // Assert.
        early.ShouldNotContain("CMD: PASS");
        Window(session).ShouldContain("CMD: PASS");
    }

    private static int[] ViewArea(GameSession session) => session.Pixels[..(160 * 320)];

    // The idle wait over land: only the player's own cell is drawn each pass.
    private static double LandIdlePassMicroseconds(GameSpeed speed) =>
        IdleTiming.PassesPerIdle * (IdleTiming.PollMicroseconds(speed) + IdleTiming.RedrawMicroseconds(1));

    // The pixels of the view cell north of the avatar, (9, 4).
    private static int[] WaterCell(GameSession session) =>
        [.. Enumerable.Range(4 * 16, 16).SelectMany(y => session.Pixels[((y * 320) + (9 * 16))..((y * 320) + (10 * 16))])];
}
