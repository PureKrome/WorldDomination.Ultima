using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The commands without the dungeon on their keys (docs/exe/ULTIMAII-commands.md). Their rules are tested in the Domain.</summary>
public sealed partial class GameSessionTests
{
    // PLAYER offsets: the weapons and the armour counts, the readied weapon, the worn armour and the magical helm.
    private const int Weapons = 0x40;
    private const int ArmourCounts = 0x60;
    private const int ReadiedWeapon = 0x2b;
    private const int Helm = 0xa5;

    [Theory]
    [InlineData('P', "CMD: PASS")]
    [InlineData('H', "CMD: HYPER WHAT?")]
    [InlineData('J', "CMD: JUMP...WHEE...")]
    [InlineData('G', "CMD: GET WHAT?")]
    [InlineData('B', "CMD: BOARD WHAT?")]
    [InlineData('V', "CMD: VIEW WHAT?")]
    public void Press_ACommandWithOneLine_PrintsItAndPassesTheTurn(char key, string line)
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(key));

        // Assert: none of them takes the food a PASS on the space bar costs.
        Window(session).ShouldBe(["", "", line, "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Press_RAndTheDigitOfAnOwnedWeapon_ReadiesIt()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[Weapons + 1] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('R'));
        PressAndAdvance(session, BiosKeys.Character('1'));

        // Assert.
        Window(session)[1..].ShouldBe(["9-QU, WHICH? 1", "DAGGER READY.", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[ReadiedWeapon].ShouldBe((byte)1);
    }

    [Fact]
    public void Press_WAndTheDigitOfArmourNotOwned_SaysSo()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[ArmourCounts + 1] = 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('W'));
        PressAndAdvance(session, BiosKeys.Character('1'));

        // Assert.
        Window(session)[1..].ShouldBe(["WHICH? 1", "CLOTH NOT OWNED!", "CMD:"]);
    }

    [Theory]
    [InlineData('U', "CMD: UNLOCK DIRECTION-EAST", "NO DOOR THERE!")]
    [InlineData('S', "CMD: STEAL DIRECT-EAST", "NO LUCK!")]
    [InlineData('O', "CMD: OFFER GOLD DIRECT-EAST", "OFFER TO WHOM?")]
    public void Press_ACommandAndADirection_PrintsTheDirectionOnce(char key, string first, string second)
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(key));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["", first, second, "CMD:"]);
    }

    [Fact]
    public void Press_S_FlagsTheSlotNamedByTheTimeTheDirectionTook()
    {
        // Arrange: 0x08 and 7 is 0, so NO LUCK! calls the guards (113a); they are only called in a village or town.
        var session = InTheVillage(random: new RandomScript(0x08));
        PressAndAdvance(session, BiosKeys.Character('S'));
        Run(session, 30);

        // Act: 32 frames of 16 ms passed in the read, 512000 microseconds, so [20] is 52.
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: slots 0-7 of array 5, and slot 52 counted from its start, which is slot 20 of array 6.
        var monsters = session.World!.Monsters;
        monsters[5, 7].ShouldBe((byte)1);
        monsters[6, 20].ShouldBe((byte)1);
        monsters[6, 19].ShouldBe((byte)0);
        monsters[6, 21].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_Q_SavesThePlaceAndTheNextPlayStartsThere()
    {
        // Arrange: one step south.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Down);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));
        var window = Window(session);
        var again = NewSession();
        _file.Current = SavedPlayer();
        ToTitle(again);
        Type(again, 'p');

        // Assert.
        window[1..].ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONE MOMENT PLEASE!", "CMD:"]);
        (again.World!.X, again.World.Y).ShouldBe(((byte)20, (byte)21));
    }

    [Fact]
    public void Press_Q_SavesTheGameSpeedAndTheKey()
    {
        // Arrange: two steps slower.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        PressAndAdvance(session, BiosKeys.CtrlLeft);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert: reset_timer leaves 0x00ff (06ac) and each Ctrl+Left adds 0x0200 (4fa0), so the word at 0x3e is 0x04ff, low byte first; 0x27 holds the last key.
        var saved = _store.Files["PLAYER"];
        saved[0x3e..0x40].ShouldBe([0xff, 0x04]);
        saved[0x27].ShouldBe((byte)'Q');
    }

    [Fact]
    public void Press_E_SavesItsOwnKeyInTheRecord()
    {
        // Arrange and act: entering a village saves the world first (22fd).
        InTheVillage();

        // Assert.
        _store.Files["PLAYER"][0x27].ShouldBe((byte)'E');
    }

    [Fact]
    public void Press_QInAVillage_IsRefused()
    {
        // Arrange.
        var session = InTheVillage();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert.
        Window(session)[1..].ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONLY OUTDOORS!", "CMD:"]);
    }

    private PlayerRecord SavedPlayer()
    {
        PlayerRecord.TryRead(_store.Files["PLAYER"], out var record);
        return record!;
    }

    [Fact]
    public void Press_Y_EchoesWhatIsTypedUntilReturn()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Y'));
        PressAndAdvance(session, BiosKeys.Character('h'));
        PressAndAdvance(session, BiosKeys.Character('i'));
        Run(session, 200);
        var typing = Window(session);
        PressAndAdvance(session, BiosKeys.Character('\r'));

        // Assert: nothing times out while the player types.
        typing[2..].ShouldBe(["CMD: YELL WHAT?", "HI"]);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_VWithAHelm_ShowsTheMapUntilAKey()
    {
        // Arrange: tile 8 everywhere.
        var session = StartedWorld(edit: bytes => bytes[Helm] = 0x01);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('V'));
        Run(session, 200);
        var viewing = Window(session);
        int lit = session.Pixels[(16 * 320) + 17];
        int outside = session.Pixels[(16 * 320) + 15];
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert: the pixel of the first cell is white, the one left of the map is black, and the helm is used up.
        viewing[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
        lit.ShouldBe(CgaColors.Palette1[3]);
        outside.ShouldBe(CgaColors.Palette1[0]);
        Window(session)[3].ShouldBe("CMD:");
        session.World!.ToPlayerRecord().ToBytes()[Helm].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(BiosKeys.Up)]
    [InlineData(BiosKeys.Down)]
    public void Press_AnArrowOnTheHelmMap_WithoutTheExtra_ClosesItAsTheOriginalDoes(int key)
    {
        // Arrange.
        var session = ViewingHelmMap();

        // Act.
        PressAndAdvance(session, (ushort)key);

        // Assert.
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_DownOnTheHelmMap_WithTheExtra_ScrollsFourRowsAPressAndStopsAtTheEnd()
    {
        // Arrange.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap();
        int start = TopRow(session);

        // Act.
        var rows = new List<int>();
        for (int i = 0; i < 8; i++)
        {
            PressAndAdvance(session, BiosKeys.Down);
            rows.Add(TopRow(session));
        }

        // Assert: seven presses reach the last view, the eighth changes nothing, and the map stays open.
        start.ShouldBe(0);
        rows.ShouldBe([4, 8, 12, 16, 20, 24, 28, 28]);
        Window(session)[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
    }

    [Fact]
    public void Press_UpOnTheHelmMap_WithTheExtra_ScrollsBackAndStopsAtTheTop()
    {
        // Arrange.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap();
        PressAndAdvance(session, BiosKeys.Down);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);
        int back = TopRow(session);
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        back.ShouldBe(0);
        TopRow(session).ShouldBe(0);
        Window(session)[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
    }

    [Theory]
    [InlineData(BiosKeys.Left)]
    [InlineData(BiosKeys.Right)]
    [InlineData(BiosKeys.Escape)]
    [InlineData(0x0020)]
    public void Press_AnotherKeyOnTheScrolledHelmMap_ClosesItAndTheNextViewStartsAtTheTop(int key)
    {
        // Arrange: two helms.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap(helms: 2);
        byte y = session.World!.Y;
        PressAndAdvance(session, BiosKeys.Down);
        byte helmsWhileScrolled = session.World.ToPlayerRecord().ToBytes()[Helm];

        // Act.
        PressAndAdvance(session, (ushort)key);
        string prompt = Window(session)[3];
        PressAndAdvance(session, BiosKeys.Character('V'));

        // Assert: scrolling costs no helm and does not move the player.
        prompt.ShouldBe("CMD:");
        helmsWhileScrolled.ShouldBe((byte)1);
        session.World.Y.ShouldBe(y);
        TopRow(session).ShouldBe(0);
    }

    [Fact]
    public void ToggleSettings_TheScrollExtraTurnedOn_AppliesAtOnceAndIsSaved()
    {
        // Arrange: the extra is the eighth to last row (the four window options come after the four extras), eight Ups from the first.
        var session = ViewingHelmMap();

        // Act.
        session.ToggleSettings();
        for (int i = 0; i < 8; i++)
        {
            session.Press(BiosKeys.Up);
        }

        session.Press(BiosKeys.Enter);
        session.Press(BiosKeys.Escape);
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        _savedExtras.ShouldBe([new GameEnhancements { ScrollHelmMap = true }]);
        TopRow(session).ShouldBe(4);
    }

    // The helm's map over a world whose row n has 0x10 (dense) in the first 1 + n / 4 columns, so the picture says which row is at the top.
    private GameSession ViewingHelmMap(byte helms = 1)
    {
        var session = StartedWorld(edit: bytes => bytes[Helm] = helms);
        for (int y = 0; y < WorldMap.Side; y++)
        {
            for (int x = 0; x < WorldMap.Side; x++)
            {
                session.World!.Map.SetTile((byte)x, (byte)y, x <= y / 4 ? (byte)0x10 : (byte)0);
            }
        }

        PressAndAdvance(session, BiosKeys.Character('V'));
        return session;
    }

    // The scroll step is four rows, so the lit width of the top line gives the row.
    private static int TopRow(GameSession session) =>
        Enumerable.Range(16, 256).Count(x => session.Pixels[(16 * 320) + x] == CgaColors.Palette1[3]) - 4;
}
