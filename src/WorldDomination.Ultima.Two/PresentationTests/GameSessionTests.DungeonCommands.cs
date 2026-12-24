using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>A, C, G and M in a tower or dungeon (docs/exe/ULTIMAII-dungeon-engine.md). The player stands at (5, 5) on level 0 facing east.</summary>
public sealed partial class GameSessionTests
{
    // PLAYER offsets: [63] the readied spell, [b6] the charges and [d7] the wands.
    private const int ReadiedSpell = 0x2d;
    private const int Charges = 0x80;
    private const int Wands = 0xa1;

    // [5d], where the world loop stores the key it read.
    private const int LastKey = 0x27;

    private const byte Chest = 0x40;

    [Theory]
    [InlineData(0x00, "CMD: ATTACK--HIT!", 0x30)]
    [InlineData(0xff, "CMD: ATTACK--MISS", 0x40)]
    public void Press_AInADungeon_SwingsAheadWithoutADirection(byte roll, string line, byte health)
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(roll));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        Window(session).ShouldBe(["IT'S DARK!", line, "IT'S DARK!", "CMD:"]);
        session.World!.Monsters[2, 4].ShouldBe(health);
    }

    [Fact]
    public void Press_AInADungeon_AKill_ShowsTheReward()
    {
        // Arrange: a hit, then the gold and the experience.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x00, 0x11, 0x01));
        PlaceMonster(session, 6, 5, kind: 1);
        session.World!.Monsters[2, 4] = 1;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        Window(session).ShouldBe(["CMD: ATTACK--HIT!", "KILLED--GOLD+11--EXP.+01", "IT'S DARK!", "CMD:"]);
        session.World.Monsters[3, 4].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_MInADungeon_ReadiesTheSpellThatCCasts()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Charges + 1] = 1);

        // Act and assert: the digit is waited for, with no idle PASS.
        PressAndAdvance(session, BiosKeys.Character('M'));
        Wait(session, CommandTiming.DungeonIdlePassMicroseconds(session.Speed) + 100_000);
        Window(session)[3].ShouldBe("CMD: MAGIC SPELL READY #");

        PressAndAdvance(session, BiosKeys.Character('1'));
        Window(session).ShouldBe(["CMD: MAGIC SPELL READY #1", "SPELL READY => LIGHT", "IT'S DARK!", "CMD:"]);

        // Act and assert: the light draws the view in the same turn.
        PressAndAdvance(session, BiosKeys.Character('C'));
        Window(session)[2].ShouldBe("CMD: CAST-LIGHT");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, 0, 0, "CMD: CAST-NONE", "NEED WAND OR STAFF!")]
    [InlineData(1, 0, 1, "CMD: CAST-LIGHT", "NEED WAND OR STAFF!")]
    [InlineData(1, 1, 0, "CMD: CAST-LIGHT", "NO SPELL!")]
    [InlineData(0, 1, 0, "IT'S DARK!", "CMD: CAST-NONE")]
    [InlineData(4, 1, 1, "IT'S DARK!", "CMD: CAST-PASSWALL-FAILED!")]
    public void Press_CInADungeon_ThatDoesNothing_SaysWhy(byte spell, byte wands, byte charges, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes =>
        {
            Ready(bytes, spell, charges);
            bytes[Wands] = wands;
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, 1, "CMD: CAST-DOWN LADDER", "TO LEVEL 01")]
    [InlineData(Wall, 0, "IT'S DARK!", "CMD: CAST-DOWN LADDER-FAILED!")]
    public void Press_CDownLadder_TestsTheCellBehindThePlayer(byte behind, byte level, string first, string second)
    {
        // Arrange: the cell behind the player, on level 1 (bugs row 25).
        var session = InTheDungeon(edit: bytes => Ready(bytes, 2, 1));
        SetCell(session, 4, 5 + 16, behind);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe(level);
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_CDownLadder_WithTheFix_TestsThePlayersOwnCell()
    {
        // Arrange.
        _bugs = OriginalBugs.Faithful with { FixDungeonLadderSpell = true };
        var session = InTheDungeon(edit: bytes => Ready(bytes, 2, 1));
        SetCell(session, 4, 5 + 16, Wall);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe((byte)1);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("C")]
    [InlineData("G")]
    [InlineData("M1")]
    public void Press_ALetterInADungeon_KeepsTheTorchAndTheStoredKey(string keys)
    {
        // Arrange: a spell that fails, so C stays inside.
        var session = InTheDungeon(edit: bytes =>
        {
            Ready(bytes, 4, 1);
            bytes[Torches] = 1;
        });
        PressAndAdvance(session, BiosKeys.Character('I'));
        byte light = session.World!.StepToggle;
        byte stored = session.World.ToPlayerRecord().ToBytes()[LastKey];

        // Act.
        foreach (char key in keys)
        {
            PressAndAdvance(session, BiosKeys.Character(key));
        }

        // Assert: the turn burns one, and [5d] still holds the E of the world loop.
        session.World.StepToggle.ShouldBe((byte)(light - 1));
        stored.ShouldBe((byte)'E');
        session.World.ToPlayerRecord().ToBytes()[LastKey].ShouldBe(stored);
    }

    [Theory]
    [InlineData(3, "CMD: CAST-UP LADDER")]
    [InlineData(5, "CMD: CAST-SURFACE")]
    public void Press_CASpellThatLeaves_GoesBackToTheWorld(byte spell, string line)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, spell, 1));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.MapNumber.ShouldBe((byte)0);
        (session.World.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
        Window(session)[2].ShouldBe(line);
    }

    [Fact]
    public void Press_CSurface_WithoutTheWorldMap_ShowsTheDiskMessage()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 5, 1));
        _store.Files.Remove(MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert: the message screen, whose key returns to the title.
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_CPasswall_OpensTheWayAhead()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 4, 1));
        SetCell(session, 6, 5, Wall);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.World!.X.ShouldBe((byte)6);
    }

    [Fact]
    public void Press_CKill_ShowsTheRewardWithoutHit()
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x11, 0x01), edit: bytes => Ready(bytes, 9, 1));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        Window(session).ShouldBe(["CMD: CAST-KILL", "KILLED--GOLD+11--EXP.+01", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_CMagicMissile_ThatDoesNotKill_PrintsNothingMore()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 7, 1));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert: 0x1e and one more.
        Window(session).ShouldBe(["IT'S DARK!", "CMD: CAST-MAGIC MISSILE", "IT'S DARK!", "CMD:"]);
        session.World!.Monsters[2, 4].ShouldBe((byte)0x21);
    }

    [Theory]
    [InlineData(0, 0x40, 0x05, "IT CONTAINS GOLD!")]
    [InlineData(0, 0x00, 0x01, "IT CONTAINS A  WEAPON")]
    [InlineData(1, 0x00, 0x00, "IT CONTAINS  ARMOUR EMPTY!")]
    [InlineData(15, 0xff, 0xff, "IT CONTAINS TRI-LITHIUM!")]
    public void Press_GOnAChest_OpensItOnce(byte level, byte kind, byte amount, string contents)
    {
        // Arrange: ladders lead down to the level of the chest.
        var session = InTheDungeon(random: AfterTurns(1 + level, kind, amount));
        for (int above = 0; above < level; above++)
        {
            SetCell(session, 5, 5 + (16 * above), LadderDown);
            PressAndAdvance(session, BiosKeys.Character('D'));
        }

        SetCell(session, 5, 5 + (16 * level), Chest);

        // Act and assert.
        PressAndAdvance(session, BiosKeys.Character('G'));
        Window(session).ShouldBe(["CMD: GET CHEST!", contents, "IT'S DARK!", "CMD:"]);

        // Act and assert: the chest is gone.
        PressAndAdvance(session, BiosKeys.Character('G'));
        Window(session)[1].ShouldBe("CMD: GET WHAT?");
    }

    private static RandomScript AfterTheEntryTurn(params byte[] rolls) => AfterTurns(1, rolls);

    // The spawn of a turn without monsters takes 62 bytes; 0xff afterwards means nothing appears and every strike misses.
    private static RandomScript AfterTurns(int turns, params byte[] rolls) => new([.. Enumerable.Repeat((byte)0xff, 62 * turns), .. rolls, 0xff]);

    private static void Ready(byte[] bytes, byte spell, byte charges)
    {
        bytes[ReadiedSpell] = spell;
        bytes[Charges + spell] = charges;
    }
}
