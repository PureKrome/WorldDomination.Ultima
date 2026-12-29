using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The plane on L (docs/ultima2/exe/ULTIMAII-space.md, "The plane on the host"). The plane starts at (20, 20) over grass, which is a landing place.</summary>
public sealed partial class GameSessionTests
{
    private const byte ParkedPlaneTile = 0x4c;
    private const int BrassButton = 0xab; // PLAYER offset.
    private const int PlaneItem = 0xa0 + 9; // PLAYER offset.

    // Longer than any round of the flight at the start speed (108 ms), in frames.
    private const int RoundFrames = 8;

    [Fact]
    public void Press_LInThePlaneWithoutTheButton_BeepsAndStaysOnTheGround()
    {
        // Arrange.
        var session = InThePlane(button: false);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 3);

        // Assert.
        string.Join(' ', FlightWindow(session)).ShouldContain("MISSING A BRASS BUTTON!");
        heard.SelectMany(action => action).ShouldContain("Beep");
        (session.World!.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Press_LInThePlane_FliesNorthOneCellARoundWithItsEngineSound()
    {
        // Arrange.
        var session = InThePlane();
        var heard = Listen(session);
        byte[] food = session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)];

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 4);

        // Assert: several cells north, one action of one sound a round, and no food eaten.
        int flown = 20 - session.World.Y;
        flown.ShouldBeGreaterThanOrEqualTo(3);
        session.World.X.ShouldBe((byte)20);
        heard.Count.ShouldBe(flown + 1);
        heard.ShouldAllBe(action => action.SequenceEqual(new[] { "Sequence5ec7" }));
        session.World.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldBe(food);
    }

    [Fact]
    public void Press_AnArrowInFlight_TurnsThePlane()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, RoundFrames * 3);

        // Assert.
        session.World!.X.ShouldBeGreaterThan((byte)21);
        session.World.Y.ShouldBe((byte)20);
        string.Join(' ', FlightWindow(session)).ShouldContain("EAST");
    }

    [Fact]
    public void Press_LInFlightOverGrass_LandsAndTakesCommandsAgain()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);
        byte y = session.World!.Y;
        Run(session, RoundFrames * 3);

        PressAndAdvance(session, BiosKeys.Down);

        // Assert: it stayed where it came down, and an arrow walks it one step again.
        session.World.Y.ShouldBe((byte)(y + 1));
        session.World.AvatarTile.ShouldBe((byte)0x26);
    }

    [Fact]
    public void Press_LInFlightElsewhere_SaysNotHereAndFliesOn()
    {
        // Arrange: nothing but water north of the start.
        var session = InThePlane();
        for (byte y = 0; y < 20; y++)
        {
            session.World!.Map.SetTile(20, y, WaterTile);
        }

        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames);
        byte before = session.World!.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert.
        string.Join(' ', FlightWindow(session)).ShouldContain("LAND--NOT HERE!!!!!");
        session.World.Y.ShouldBeLessThan(before);
    }

    [Fact]
    public void Press_XAboardThePlane_LeavesItOnTheCell()
    {
        // Arrange.
        var session = InThePlane();
        session.World!.RefreshView(); // As the end of B's turn does.

        // Act.
        PressAndAdvance(session, BiosKeys.Character('X'));

        // Assert.
        session.World!.AvatarTile.ShouldNotBe((byte)0x26);
        session.World.Map.TileAt(20, 20).ShouldBe(ParkedPlaneTile);
    }

    [Fact]
    public void Press_LInFlightOverGrass_EndsTheFlightWithoutABeep()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert: the key went to the flight, so [5d] still holds the L that started it.
        heard.SelectMany(action => action).ShouldNotContain("Beep");
        Window(session).ShouldContain("CMD: LAND PLANE.");
        session.World!.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)'L');
    }

    [Theory]
    [InlineData("West", -1, 0)]
    [InlineData("South", 0, 1)]
    public void Press_AnArrowInFlight_FliesThatWay(string arrow, int stepX, int stepY)
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        PressAndAdvance(session, arrow == "West" ? BiosKeys.Left : BiosKeys.Down);
        Run(session, RoundFrames);
        (int x, int y) = (session.World!.X, session.World.Y);

        // Act.
        Run(session, RoundFrames);

        // Assert.
        Math.Sign(session.World.X - x).ShouldBe(stepX);
        Math.Sign(session.World.Y - y).ShouldBe(stepY);
    }

    [Fact]
    public void Press_LInAVillage_FliesOutAndStopsOnTheWorldMap()
    {
        // Arrange: a plane under the player inside the village.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[BrassButton] = 1;
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);

        // Act: more rounds than the village is high.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 70);
        (byte x, byte y) = (world.X, world.Y);
        Run(session, RoundFrames * 3);

        // Assert: back where the village was entered, and no longer flying.
        world.MapNumber.ShouldBe((byte)0);
        (world.X, world.Y).ShouldBe((x, y));
        (x, y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Press_CtrlLeftInFlight_RecordsTheSlowerSpeed()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        byte[] before = session.World!.ToPlayerRecord().ToBytes();

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, RoundFrames * 2);

        // Assert: [74] is at PLAYER offset 0x3e.
        session.World.ToPlayerRecord().ToBytes()[0x3e..0x40].ShouldNotBe(before[0x3e..0x40]);
    }

    [Fact]
    public void Press_LOverGroundThatChanges_FliesSlowerThanOverOneTile()
    {
        // Arrange: every other row differs, so each cell flown redraws the whole view.
        var session = InThePlane();
        var map = session.World!.Map;
        for (byte y = 0; y < 64; y += 2)
        {
            for (byte x = 0; x < 64; x++)
            {
                map.SetTile(x, y, 0x0c);
            }
        }

        session.World.RefreshView();
        var heard = Listen(session);

        // Act: 96 frames are 1.6 s, about 44 rounds over one tile and 15 over changing ground.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 96);

        // Assert.
        heard.Count.ShouldBeInRange(5, 25);
    }

    [Fact]
    public void Press_LInAVillage_WithTheWorldMapUnreadable_StopsAtWrongDisk()
    {
        // Arrange.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[BrassButton] = 1;
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);
        _store.Files.Remove(MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 70);
        var heard = Listen(session);
        Run(session, RoundFrames * 3);

        // Assert: the message screen is up and the flight no longer sounds.
        heard.ShouldBeEmpty();
        session.TextRow(0).ShouldNotContain("CMD:");
        world.MapNumber.ShouldNotBe((byte)0);
    }

    [Fact]
    public void Press_AnArrowInFlight_IsNotStoredAsTheLastKey()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, RoundFrames * 2);

        // Assert: [5d] still holds the L that started the flight.
        session.World!.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)'L');
    }

    private GameSession InThePlane(bool button = true)
    {
        var session = StartedWorld(edit: bytes =>
        {
            bytes[BrassButton] = (byte)(button ? 1 : 0);
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(20, 20, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);
        return session;
    }
}
