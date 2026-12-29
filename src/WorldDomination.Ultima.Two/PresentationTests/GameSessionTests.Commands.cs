using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The command text window and the status panel (docs/ultima2/exe/ULTIMAII-textwindow.md).</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Press_PWithACharacter_ShowsThePromptAndTheStatusPanel()
    {
        // Arrange & Act: hit points 4 and food 04 00 00 are below 100.
        var session = StartedWorld();

        // Assert.
        Window(session).ShouldBe(["", "", "", "CMD:"]);
        Status(session).ShouldBe(["H.P.=0004", "FOOD=0400", "EXP.=0000", "GOLD=0000"]);
        ColoursIn(session, 35, 20, 4).ShouldContain(CgaColors.Palette1[2]);
        ColoursIn(session, 35, 22, 4).ShouldNotContain(CgaColors.Palette1[2]);
    }

    [Fact]
    public void Press_AnArrow_EchoesTheDirectionAndShowsTheNextPrompt()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert: the step also took 0.19 food.
        Window(session).ShouldBe(["", "", "CMD: NORTH", "CMD:"]);
        Status(session)[1].ShouldBe("FOOD=0399");
    }

    [Fact]
    public void Press_AnArrowIntoWater_SaysInvalidMove()
    {
        // Arrange: tile 0 (water) is south of the start.
        var session = StartedWorld(neighbourTile: 0x00);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: SOUTH--INVALID MOVE!", "CMD:"]);
    }

    [Fact]
    public void Press_ALetterThatIsNotACommandKey_IsIllegalAndPassesTheTurn()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('?'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: -ILLEGAL COMMAND!", "CMD:"]);
    }

    [Fact]
    public void Press_TheSpaceBar_PassesAtTheCostOfFood()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: 090c takes BCD 10 from the low food byte: 04 00 00 becomes 03 99 90.
        Window(session).ShouldBe(["", "", "CMD: PASS", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldBe([0x03, 0x99, 0x90]);
    }

    [Fact]
    public void Advance_NoKeyForTwoSeconds_PrintsPassAndTheTurnRuns()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: about 1.9 seconds is not enough, a little more is.
        Run(session, 110);
        var early = Window(session);
        Run(session, 30);

        // Assert.
        early.ShouldBe(["", "", "", "CMD:"]);
        Window(session).ShouldBe(["", "", "CMD: PASS", "CMD:"]);
    }

    [Fact]
    public void Press_AThenNoDirection_IgnoresOtherKeysAndGivesUpWithPass()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: x is ignored; the read gives up after about 2.5 seconds, without the food a pass costs.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Character('x'));
        var waiting = Window(session);
        Run(session, 160);

        // Assert.
        waiting.ShouldBe(["", "", "", "CMD: ATTACK--"]);
        Window(session).ShouldBe(["", "", "CMD: ATTACK--PASS", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Press_AThenADirectionThatKills_PrintsTheHitAndTheReward()
    {
        // Arrange: hit, gold (6 and 0x17) or 1 = 07, experience (1 and 3) + 1 = 02.
        var session = StartedWorld(random: new RandomScript(0x00, 0x06, 0x01, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x08;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(21, 20, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["", "CMD: ATTACK--EAST--HIT!!!", "KILLED--GOLD+07--EXP.+02", "CMD:"]);
        Status(session)[2].ShouldBe("EXP.=0002");
        Status(session)[3].ShouldBe("GOLD=0007");
    }

    [Fact]
    public void Press_AThenADirectionWithNobodyThere_Misses()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Left);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ATTACK--WEST--MISS", "CMD:"]);
    }

    [Fact]
    public void Press_AStepWhileAMonsterParalysesTheLegs_ShowsBothTexts()
    {
        // Arrange: the special of tile 0x34 hits (random 0 below 0x20) and sets the movement countdown to 5.
        var session = StartedWorld(random: new RandomScript(0x00, 0x05, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x34;
        world.Map.SetTile(21, 20, 0x34);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);
        var struck = Window(session);
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        struck.ShouldBe(["", "CMD: NORTH", "LEGS PARALIZED!", "CMD:"]);
        Window(session)[1..3].ShouldContain("CMD: NORTH--PARALIZED!");
        Window(session).ShouldContain("--INVALID MOVE!");
    }

    [Fact]
    public void Press_AStepWhileASleepSpellHits_SleepsThroughTheNextTurns()
    {
        // Arrange: the special of tile 0x3c sets the action countdown to 3; the first sleeping turn follows at once.
        var session = StartedWorld(random: new RandomScript(0x00, 0x03, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x3c;
        world.Map.SetTile(21, 20, 0x3c);

        // Act.
        session.Press(BiosKeys.Up);
        session.Advance(Frame);
        var asleep = Window(session);
        Run(session, 30);

        // Assert.
        asleep.ShouldBe(["", "CMD: NORTH", "SLEEP SPELL!", "CMD: ZZZZZZZZZZZZZZZZZZZZ"]);
        world.ActionBlockTimer.ShouldBe((byte)0);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_CAndMInTheWorld_PrintTheSpellTexts()
    {
        // Arrange: spell 3 is readied.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));
        var cast = Window(session);
        PressAndAdvance(session, BiosKeys.Character('M'));
        PressAndAdvance(session, BiosKeys.Character('7'));

        // Assert.
        cast.ShouldBe(["", "", "CMD: CAST-UP LADDER-FAILED!", "CMD:"]);
        Window(session).ShouldBe(["CMD: CAST-UP LADDER-FAILED!", "CMD: MAGIC SPELL READY #7", "SPELL READY => MAGIC MISSILE", "CMD:"]);
    }

    [Fact]
    public void Press_FOnFoot_SaysWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('F'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: FIRE WHAT?", "CMD:"]);
    }

    private static void Run(GameSession session, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            session.Advance(Frame);
        }
    }

    private static string[] Status(GameSession session) =>
        [.. Enumerable.Range(20, 4).Select(row => session.TextRow(row)[30..].TrimEnd())];

    private static HashSet<int> ColoursIn(GameSession session, int column, int row, int cells)
    {
        var colours = new HashSet<int>();
        for (int y = row * 8; y < (row * 8) + 8; y++)
        {
            for (int x = column * 8; x < (column + cells) * 8; x++)
            {
                colours.Add(session.Pixels[(y * 320) + x]);
            }
        }

        return colours;
    }
}
