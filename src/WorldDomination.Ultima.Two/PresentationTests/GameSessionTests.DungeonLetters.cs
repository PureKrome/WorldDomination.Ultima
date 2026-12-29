using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The letters that run the world's handlers in a tower or dungeon (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player stands at (5, 5) facing east.</summary>
public sealed partial class GameSessionTests
{
    // PLAYER offsets: [58]-[59] the gold (hundreds first), the strange coin (SpaceOffsets.StrangeCoin).
    private const int GoldHundreds = 0x22;
    private const int Coins = 0xad;

    public static TheoryData<char> Letters => [.. Enumerable.Range('A', 26).Select(code => (char)code)];

    [Theory]
    [MemberData(nameof(Letters))]
    public void Press_EveryLetterInADungeon_BurnsOneTurnOfTorchAndKeepsTheStoredKey(char letter)
    {
        // Arrange: a lit torch, and a spell that fails so that C stays inside.
        var session = InTheDungeon(edit: bytes =>
        {
            Ready(bytes, 4, 1);
            bytes[Torches] = 1;
        });
        PressAndAdvance(session, BiosKeys.Character('I'));
        byte light = session.World!.StepToggle;
        byte stored = session.World.ToPlayerRecord().ToBytes()[LastKey];

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        foreach (ushort key in Answers(letter))
        {
            PressAndAdvance(session, key);
        }

        // Assert: [5d] still holds the E of the world loop (only 0936 stores it) and the torch is not cleared.
        session.World.StepToggle.ShouldBe((byte)(light - 1));
        stored.ShouldBe((byte)'E');
        session.World.ToPlayerRecord().ToBytes()[LastKey].ShouldBe(stored);
        Window(session)[3].ShouldBe("CMD:");
    }

    // The keys a command waits for: a digit, a direction, the return of Y)ell or any key to leave the status screen.
    private static ushort[] Answers(char letter) => letter switch
    {
        'M' => [BiosKeys.Character('1')],
        'R' or 'W' => [BiosKeys.Character('0')],
        'O' or 'S' or 'T' or 'U' => [BiosKeys.Right],
        'Y' => [BiosKeys.Enter],
        'Z' => [BiosKeys.Character(' ')],
        _ => []
    };

    [Theory]
    [InlineData('E', "CMD: ENTER WHAT?")]
    [InlineData('F', "CMD: FIRE WHAT?")]
    [InlineData('H', "CMD: HYPER WHAT?")]
    [InlineData('J', "CMD: JUMP...WHEE...")]
    [InlineData('L', "CMD: LAUNCH WHAT?")]
    [InlineData('P', "CMD: PASS")]
    [InlineData('V', "CMD: VIEW WHAT?")]
    [InlineData('X', "CMD: X-IT WHAT?")]
    public void Press_AOneLineLetterInADungeon_SaysItAndRunsTheTurn(char letter, string line)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        Window(session).ShouldBe(["IT'S DARK!", line, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_BInADungeon_SaysThinkAgain()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('B'));

        // Assert.
        Window(session).ShouldBe(["CMD: BOARD", "THINK AGAIN A", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_QInADungeon_RefusesAndWritesNothing()
    {
        // Arrange.
        var session = InTheDungeon();
        byte[] saved = [.. _store.Files["PLAYER"]];

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert.
        Window(session).ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONLY OUTDOORS!", "IT'S DARK!", "CMD:"]);
        _store.Files["PLAYER"].ShouldBe(saved);
    }

    [Fact]
    public void Press_VInADungeon_WithAHelm_UsesNone()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Helm] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('V'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: VIEW WHAT?");
        session.World!.ToPlayerRecord().ToBytes()[Helm].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(0, "CMD: NEGATE TIME HOW?", "YOU'RE NOT EINSTEIN")]
    [InlineData(1, "CMD: NEGATE TIME", "YOU RUB A COIN...")]
    public void Press_NInADungeon_NegatesOrAsks(byte coins, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Coins] = coins);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Theory]
    [InlineData('R', "9-QU, WHICH? 0", "HANDS READY.")]
    [InlineData('W', "WHICH? 0", "SKIN READY.")]
    public void Press_RAndWInADungeon_ReadADigit(char letter, string asked, string ready)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        PressAndAdvance(session, BiosKeys.Character('0'));

        // Assert.
        Window(session).ShouldBe([asked, ready, "IT'S DARK!", "CMD:"]);
    }

    [Theory]
    [InlineData('S', "CMD: STEAL DIRECT-EAST", "NO LUCK!")]
    [InlineData('T', "CMD: TRANSACT-EAST", "FUNNY, NO RESPONSE!")]
    [InlineData('U', "CMD: UNLOCK DIRECTION-EAST", "NO DOOR THERE!")]
    public void Press_STAndUInADungeon_ReadADirectionAndFindNothing(char letter, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_TInADungeon_AtAMonster_GetsNoResponse()
    {
        // Arrange.
        var session = InTheDungeon();
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session)[1].ShouldBe("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Press_OInADungeon_WithNobodyThere_AsksWhom()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('O'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["CMD: OFFER GOLD DIRECT-EAST", "OFFER TO WHOM?", "IT'S DARK!", "CMD:"]);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(0, true)]
    public void Press_OInADungeon_PaysAMonsterOnAnyLevelUnlessFixed(byte level, bool fix)
    {
        // Arrange: a monster beside the player by x and y, on this level or the next one (bugs row 26).
        bool refused = fix && level != 0;
        _bugs = OriginalBugs.Faithful with { FixDungeonOfferLevel = fix };
        var session = InTheDungeon(edit: bytes => bytes[GoldHundreds] = 0x01);
        PlaceMonster(session, 6, 5, kind: 1);
        session.World!.Monsters[4, 4] = level;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('O'));
        PressAndAdvance(session, BiosKeys.Right);
        if (!refused)
        {
            PressAndAdvance(session, BiosKeys.Character('1'));
        }

        // Assert.
        if (refused)
        {
            Window(session)[1].ShouldBe("OFFER TO WHOM?");
            session.World.ToPlayerRecord().ToBytes()[GoldHundreds].ShouldBe((byte)0x01);
        }
        else
        {
            Window(session).ShouldBe(["HOW MUCH (*100) ? 1", "THANK YOU VERY MUCH!", "IT'S DARK!", "CMD:"]);
            session.World.ToPlayerRecord().ToBytes()[GoldHundreds].ShouldBe((byte)0x00);
        }
    }

    [Fact]
    public void Press_YInADungeon_EchoesUntilReturn()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Y'));
        PressAndAdvance(session, BiosKeys.Character('H'));
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Enter);

        // Assert.
        Window(session).ShouldBe(["HI", "", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_ZInADungeon_WhenTheTorchBurnsOutAfterTheStatusScreen_LeavesABlankView()
    {
        // Arrange: a torch burns 150 turns; the turn of I is the first, so 148 more leave one turn of light.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        ViewHasInk(session).ShouldBeTrue();

        // Act: the status screen and the key that leaves it.
        PressAndAdvance(session, BiosKeys.Character('Z'));
        session.TextRow(TextScreen.ScrollTopRow).ShouldNotStartWith("CMD:");
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: coming back is a mode set, so there is no last view to keep.
        Window(session)[2].ShouldBe("TORCH BURNED OUT!");
        ViewHasInk(session).ShouldBeFalse();
    }

    [Theory]
    [InlineData('S')]
    [InlineData('T')]
    [InlineData('U')]
    [InlineData('O')]
    public void Advance_NoDirectionInADungeon_PassesAndRunsTheTurn(char letter)
    {
        // Arrange.
        var session = InTheDungeon();
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Act.
        Wait(session, CommandTiming.DirectionMicroseconds + 100_000);

        // Assert.
        Window(session)[3].ShouldBe("CMD:");
        Window(session)[1].ShouldEndWith("PASS");
    }
}
