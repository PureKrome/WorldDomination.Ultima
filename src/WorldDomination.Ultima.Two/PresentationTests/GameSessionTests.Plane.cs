using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The plane on L (docs/exe/ULTIMAII-space.md, "The plane on the host"). The plane starts at (20, 20) over grass, which is a landing place.</summary>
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

        // Assert: it stays where it came down, and the arrows walk the plane one step again.
        Window(session).ShouldContain("CMD: LAND PLANE.");
        session.World.Y.ShouldBe(y);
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
