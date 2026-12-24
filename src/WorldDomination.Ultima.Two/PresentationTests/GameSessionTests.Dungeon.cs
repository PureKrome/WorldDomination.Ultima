using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>A tower or dungeon on the keyboard (docs/exe/ULTIMAII-dungeon-engine.md). The player enters at (5, 5) on level 0 facing east.</summary>
public sealed partial class GameSessionTests
{
    private const byte DungeonTile = 0x24;

    // PLAYER offsets: [64] torches and [66] tools.
    private const int Torches = 0x2e;
    private const int Tools = 0x30;

    private const byte LadderUp = 0x10;
    private const byte LadderDown = 0x20;
    private const byte Wall = 0x80;

    [Theory]
    [InlineData(TowerTile, 4, "CMD: ENTER-TOWER")]
    [InlineData(DungeonTile, 5, "CMD: ENTER-DUNGEON")]
    public void Press_EOnATowerOrDungeon_EntersItInTheDark(byte tile, byte map, string line)
    {
        // Arrange.
        var session = StartedOn(tile);
        AddDungeon(map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the turn that follows E clears the view and says so.
        session.World!.MapNumber.ShouldBe(map);
        Window(session).ShouldBe(["", line, "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_I_LightsATorchAndDrawsTheView()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        Window(session)[2].ShouldBe("CMD: IGNITE TORCH");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_IWithNoTorch_StaysDark()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        Window(session).ShouldBe(["CMD: IGNITE TORCH", "NONE OWNED!", "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_Space_WhenTheTorchBurnsOut_KeepsTheViewUntilTheNextTurn()
    {
        // Arrange: a torch burns 150 turns; the one of I is the first.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        // Act and assert: the last turn prints the text over the view that was drawn before it.
        PressAndAdvance(session, BiosKeys.Character(' '));
        Window(session).ShouldBe(["CMD: PASS", "CMD: PASS", "TORCH BURNED OUT!", "CMD:"]);
        ViewHasInk(session).ShouldBeTrue();

        // Act and assert: the next one is dark.
        PressAndAdvance(session, BiosKeys.Character(' '));
        Window(session).ShouldBe(["TORCH BURNED OUT!", "CMD: PASS", "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Theory]
    [InlineData(BiosKeys.Up, "CMD: ADVANCE", 6, 5)]
    [InlineData(BiosKeys.Down, "CMD: RETREAT", 4, 5)]
    [InlineData(BiosKeys.Left, "CMD: TURN LEFT", 5, 5)]
    [InlineData(BiosKeys.Right, "CMD: TURN RIGHT", 5, 5)]
    public void Press_AnArrow_MovesOrTurns(ushort key, string line, byte x, byte y)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, key);

        // Assert.
        Window(session)[1].ShouldBe(line);
        session.World!.X.ShouldBe(x);
        session.World.Y.ShouldBe(y);
    }

    [Fact]
    public void Press_UpIntoAWall_IsBlocked()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 6, 5, Wall);
        PressAndAdvance(session, BiosKeys.Character(' ')); // The next key reads the cells this turn saw.

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        Window(session)[1].ShouldBe("CMD: ADVANCE-BLOCKED!");
        session.World!.X.ShouldBe((byte)5);
    }

    [Fact]
    public void Press_KOnALadderUpOnLevelZero_LeavesToTheWorld()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 5, 5, LadderUp);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert: the next turn is the world's, at the entrance.
        session.World!.MapNumber.ShouldBe((byte)0);
        (session.World.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
        Window(session)[2].ShouldBe("CMD: KLIMB");
    }

    [Fact]
    public void Press_DOnALadderDown_GoesDownALevel()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 5, 5, LadderDown);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe((byte)1);
        Window(session).ShouldBe(["CMD: DESCEND", "TO LEVEL 01", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_KWithoutALadder_SaysWhat()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: KLIMB-WHAT?");
    }

    [Fact]
    public void Press_ALetterWithoutADungeonHandler_DoesNothing()
    {
        // Arrange.
        var session = InTheDungeon();
        string[] before = Window(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Assert.
        Window(session).ShouldBe(before);
    }

    [Fact]
    public void Press_ADigit_IsIllegal()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: -ILLEGAL COMMAND!");
    }

    [Fact]
    public void Advance_NoKeyInADungeon_PassesAfterItsOwnWait()
    {
        // Arrange.
        var session = InTheDungeon();
        string[] before = Window(session);
        double wait = CommandTiming.DungeonIdlePassMicroseconds(session.Speed);
        wait.ShouldBeGreaterThan(CommandTiming.IdlePassMicroseconds(session.Speed));

        // Act and assert: not yet after the overworld's wait.
        Wait(session, CommandTiming.IdlePassMicroseconds(session.Speed) + 100_000);
        Window(session).ShouldBe(before);

        // Act and assert.
        Wait(session, wait);
        Window(session)[1].ShouldBe("CMD: PASS");
    }

    [Fact]
    public void Press_Space_AStrongMagicMonster_PutsThePlayerToSleep()
    {
        // Arrange: 62 random bytes for the entry turn's spawn and 60 for the next one (one slot is taken), then a special strike and two turns of sleep.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 122), 0x00, 0x02, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 7);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: the sleeping turn prints its letters and reads no key.
        Window(session)[0].ShouldBe("IT'S DARK!");
        Window(session)[1].ShouldStartWith("CMD: ZZZZ");

        // Act and assert: it ends by itself and the player can act again.
        Wait(session, 500_000);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_Space_AKillingBlow_ShowsTheDeath()
    {
        // Arrange: 4 hit points; the strike is ordinary (0x40), hits (0x00) and takes 0x77.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 122), 0x40, 0x00, 0x77, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session)[2].ShouldBe("A IS DEAD!");
        session.World!.MapNumber.ShouldBe((byte)5);
    }

    [Fact]
    public void Press_Up_IntoATrapWithoutTools_KillsAndClearsTheView()
    {
        // Arrange: lit on level 1, after the spawns of the E, I and D turns (62 bytes each); the trap byte is below the level.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 186), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.TextRow(TextScreen.ScrollTopRow + 2).ShouldStartWith("A IS DEAD!");
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_Up_IntoATrapWithATool_UsesIt()
    {
        // Arrange.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 124), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Tools] = 2);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.World!.ToPlayerRecord().ToBytes()[Tools].ShouldBe((byte)1);
        Window(session)[0].ShouldBe("ARGH! A TRAP!");
    }

    [Fact]
    public void Press_I_WithoutTheSpriteFile_ShowsTheDiskMessage()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        _store.Files.Remove("MONSTERS");

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the message screen, whose key returns to the title.
        InkIn(session, 0, 11).ShouldBeTrue();
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    private GameSession InTheDungeon(Action<byte[]>? edit = null, Domain.Talk.IRandomByte? random = null)
    {
        var session = StartedWorld(random: random, edit: edit);
        session.World!.Map.SetTile(20, 20, DungeonTile);
        session.World.RefreshView();
        AddDungeon(5);
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    // Open cells, but a wall at (15, 15) of every level, where a spawn roll of 0xff looks: no monster appears by itself.
    private void AddDungeon(byte map)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, map);
        var cells = new byte[WorldMap.Size + 0x80];
        for (int level = 0; level < 16; level++)
        {
            cells[(level * 0x100) + 0xff] = Wall;
        }

        _store.Files[names.Map] = cells;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        _store.Files["MONSTERS"] = new byte[0x800];
    }

    // A cell of level 0: the map's 4096 bytes are 16 levels of 16 x 16 cells.
    private static void SetCell(GameSession session, int x, int y, byte value)
    {
        int index = (y * 16) + x;
        session.World!.Map.SetTile((byte)(index % WorldMap.Side), (byte)(index / WorldMap.Side), value);
    }

    private static void PlaceMonster(GameSession session, byte x, byte y, byte kind)
    {
        var monsters = session.World!.Monsters;
        monsters[0, 4] = x;
        monsters[1, 4] = y;
        monsters[2, 4] = 0x40;
        monsters[3, 4] = kind;
        monsters[4, 4] = 0;
        SetCell(session, x, y, kind);
    }

    private static void Wait(GameSession session, double microseconds)
    {
        for (double left = microseconds; left > 0; left -= Frame.TotalMicroseconds)
        {
            session.Advance(Frame);
        }
    }

    // Any pixel of the view area (rows 0 to 159) that is not black.
    private static bool ViewHasInk(GameSession session) => session.Pixels.AsSpan(0, 160 * 320).ContainsAnyExcept(CgaColors.Palette1[0]);
}
