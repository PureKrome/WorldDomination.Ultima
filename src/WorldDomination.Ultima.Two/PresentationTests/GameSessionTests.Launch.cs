using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The L command: the flight screen and the touchdown on the keyboard (docs/ultima2/exe/ULTIMAII-space.md, "Host").</summary>
public sealed partial class GameSessionTests
{
    // PLAYER offsets: [62] the armour, [e5] the fuel and the ANKH that boarding needs.
    private const int Armour = 0x2c;
    private const int Fuel = 0xaf;
    private const int Ankh = 0xa0 + 7;

    // The map tile of a parked rocket.
    private const byte ParkedRocketTile = 0x50;

    // Longer than the hyperwarp-in of the start.
    private const int FlightFrames = 600;

    [Fact]
    public void Press_LOnFoot_AsksWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: LAUNCH WHAT?", "CMD:"]);
    }

    [Fact]
    public void Press_LInARocketWithoutFuel_SaysItCannotLaunch()
    {
        // Arrange.
        var session = InTheRocket(fuel: 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Assert.
        Window(session).ShouldBe(["CMD: LAUNCH--ROCKET", "A METALLIC VOICE SAYS:", "SHIP INCAPABLE OF LAUNCH!", "CMD:"]);
    }

    [Fact]
    public void Press_LInARocket_FliesToTheEarthOrbitAndShowsThePanel()
    {
        // Arrange.
        var session = InTheRocket();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert.
        FlightWindow(session).ShouldBe(["", "HYPERWARP ENGAGED!", "YOU ARE ORBITING EARTH.", "CMD:"]);
        Status(session).ShouldBe(["  FUEL=09", "  XENO=06", "  YAKO=06", "  ZABO=06"]);
        session.Pixels.Take(320 * 160).ShouldContain(CgaColors.Palette1[3]);
    }

    [Fact]
    public void Press_AnArrowInFlight_Steers()
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        PressAndAdvance(session, BiosKeys.Left);

        // Assert.
        FlightWindow(session)[2..].ShouldBe(["CMD: LEFT", "CMD:"]);
    }

    [Fact]
    public void Press_LInOrbit_WalksTheViewAndAKeyLandsOnGoodGround()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        var walking = FlightWindow(session);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        walking[3].ShouldBe("(PRESS ANY KEY)");
        session.World!.Era.ShouldBe((byte)4);
        Status(session)[0].ShouldStartWith("H.P.=");
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_AKeyOverBadGround_Kills()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x04);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
    }

    [Fact]
    public void Press_LWithWeakArmour_ExplodesAndAKeyReturnsToTheTitle()
    {
        // Arrange.
        var session = InTheRocket(armour: 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);
        var exploded = FlightWindow(session);
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert.
        exploded.ShouldContain("YOU HAVE EXPLODED!");
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Theory]
    [InlineData("545", "YOU ARE ORBITING MERCURY.")]
    [InlineData("123", "YOU ARE IN DEEP SPACE.")]
    public void Press_HAndThreeDigitsInFlight_Hyperwarps(string coordinates, string arrival)
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        Hyperwarp(session, coordinates);

        // Assert: the launch used one unit of fuel and the hyperwarp another.
        FlightWindow(session).ShouldContain(arrival);
        Status(session).ShouldBe(["  FUEL=08", "  XENO=0" + coordinates[0], "  YAKO=0" + coordinates[1], "  ZABO=0" + coordinates[2]]);
    }

    [Fact]
    public void Press_HToTheSun_EndsTheFlightAndAKeyReturnsToTheTitle()
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        Hyperwarp(session, "444");
        var burnt = FlightWindow(session);
        var playfield = session.Pixels.Take(320 * 160).Distinct().ToArray();
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert.
        burnt.ShouldContain("YOU HIT THE SUN!");
        playfield.ShouldBe([CgaColors.Palette1[0]]);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    private static void Hyperwarp(GameSession session, string coordinates)
    {
        PressAndAdvance(session, BiosKeys.Character('H'));
        foreach (char digit in coordinates)
        {
            PressAndAdvance(session, BiosKeys.Character(digit));
        }

        Run(session, FlightFrames);
    }

    // The window is 31 wide in flight, so a row is read up to the panel's labels, which start with two spaces.
    private static string[] FlightWindow(GameSession session) =>
        [.. Enumerable.Range(20, 4).Select(row => session.TextRow(row)[..30].TrimEnd())];

    private GameSession InTheRocket(byte fuel = 0x10, byte armour = 5)
    {
        var session = StartedWorld(edit: bytes =>
        {
            bytes[Fuel] = fuel;
            bytes[Armour] = armour;
            bytes[Ankh] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(20, 20, ParkedRocketTile);
        world.RefreshView();
        BoardCommand.Run(world);
        return session;
    }

    private GameSession InOrbit()
    {
        var session = InTheRocket();
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);
        return session;
    }

    // The map the landing on Earth loads: era 4.
    private void AddEarth(byte tile)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 4, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, tile, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
    }
}
