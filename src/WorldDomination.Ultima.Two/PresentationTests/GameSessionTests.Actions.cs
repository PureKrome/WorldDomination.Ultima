using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The E, N and T commands on the keyboard (docs/exe/ULTIMAII-textwindow.md, "E, N and T").</summary>
public sealed partial class GameSessionTests
{
    // Map tiles; the terrain of cmd_E_enter is the tile divided by 4.
    private const byte VillageTile = 0x14;
    private const byte TowerTile = 0x1c;
    private const byte SignTile = 0x28;

    // PLAYER offsets: [e3] the STRANGE COIN and [47] the class.
    private const int StrangeCoin = 0xad;
    private const int CharacterClass = 0x11;

    [Fact]
    public void Press_EWithNothingToEnter_SaysWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ENTER WHAT?", "CMD:"]);
    }

    [Fact]
    public void Press_EOnASign_ReadsTheTextOfTheEra()
    {
        // Arrange: the character is in era 2.
        var session = StartedOn(SignTile);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "CMD: ENTER-THE SIGN READS:", "ANOS: 1423 B.C.", "CMD:"]);
    }

    [Fact]
    public void Press_EOnAVillage_EntersIt()
    {
        // Arrange.
        var session = StartedOn(VillageTile);
        AddVillage();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ENTER-VILLAGE", "CMD:"]);
        session.World!.MapNumber.ShouldBe((byte)1);
    }

    [Fact]
    public void Press_EOnATower_DoesNothingWhileItHasNoHost()
    {
        // Arrange.
        var session = StartedOn(TowerTile);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "", "", "CMD:"]);
        session.World!.MapNumber.ShouldBe((byte)0);
    }

    [Fact]
    public void Press_NWithoutAStrangeCoin_AsksHow()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert.
        Window(session).ShouldBe(["", "CMD: NEGATE TIME HOW?", "YOU'RE NOT EINSTEIN", "CMD:"]);
    }

    [Fact]
    public void Press_NWithAStrangeCoin_UsesItAndStartsTheCountdown()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[StrangeCoin] = 0x01);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert: the turn that used the coin already counted one down.
        Window(session).ShouldBe(["", "CMD: NEGATE TIME", "YOU RUB A COIN...", "CMD:"]);
        session.World!.NegateTimeTimer.ShouldBe((byte)19);
        session.World.ToPlayerRecord().ToBytes()[StrangeCoin].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_TAndADirection_PrintsTheAnswerOnce()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        var waiting = Window(session);
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        waiting.ShouldBe(["", "", "", "CMD: TRANSACT-"]);
        Window(session).ShouldBe(["", "CMD: TRANSACT-EAST", "FUNNY, NO RESPONSE!", "CMD:"]);
    }

    [Fact]
    public void Press_TThenNoDirection_GivesUpWithPass()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        Run(session, 160);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: TRANSACT-PASS", "CMD:"]);
    }

    [Fact]
    public void Press_TToATlkPerson_PausesBeforeTheNextPrompt()
    {
        // Arrange: object 0x81 speaks the first string of the village's TLK file.
        var session = InTheVillage();
        var world = session.World!;
        Place(world, x: 32, y: 62, tile: 0x60);
        world.Monsters[5, 4] = 0x81;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        session.Press(BiosKeys.Right);
        session.Advance(Frame);
        var paused = Window(session);
        Run(session, 90);

        // Assert.
        paused[3].ShouldBe("HELLO");
        Window(session)[2..].ShouldBe(["HELLO", "CMD:"]);
    }

    [Fact]
    public void Press_TToAWizard_WaitsForTheDigitOfTheMenu()
    {
        // Arrange: the wizard's shop is the south-west quarter of a village, over the counter.
        var session = InTheVillage(edit: bytes => bytes[CharacterClass] = 2);
        var world = session.World!;
        world.Map.SetTile(32, 62, 0x7c);
        world.Map.SetTile(33, 62, 0x68);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
        var asked = Window(session);
        PressAndAdvance(session, BiosKeys.Character('0'));

        // Assert: no idle PASS and no time-out while the menu waits.
        asked[3].ShouldBe("BIR IKI UC...?");
        Window(session).ShouldContain("UGURLA OLSUN!");
        Window(session)[3].ShouldBe("CMD:");
    }

    private static void Place(OverworldState world, byte x, byte y, byte tile)
    {
        world.Monsters[0, 4] = x;
        world.Monsters[1, 4] = y;
        world.Monsters[3, 4] = tile;
    }

    private GameSession StartedOn(byte tile)
    {
        var session = StartedWorld();
        session.World!.Map.SetTile(20, 20, tile);
        session.World.RefreshView();
        return session;
    }

    private GameSession InTheVillage(Action<byte[]>? edit = null, Domain.Talk.IRandomByte? random = null)
    {
        var session = StartedWorld(random: random, edit: edit);
        session.World!.Map.SetTile(20, 20, VillageTile);
        session.World.RefreshView();
        AddVillage();
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    private void AddVillage()
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 1);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var talk = new byte[MonsterBlock.Size];
        "HELLO"u8.CopyTo(talk.AsSpan(1));
        _store.Files[names.Talk] = talk;
    }
}
