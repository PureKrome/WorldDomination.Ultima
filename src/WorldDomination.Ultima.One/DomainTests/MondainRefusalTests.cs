using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// The refused-command stubs 1194-124e (each a call to refuse, 117e, from the table at CS:20b1) and the move
/// command 0696, row by row: text, sound, gem-lit flag, turn consumption and the cursor.
/// </summary>
public sealed class MondainRefusalTests
{
    private const int SoundFlag = 0x38;

    public static TheoryData<MondainRefusal, string[]> Refusals => new()
    {
        { MondainRefusal.Board, ["Board?"] },
        { MondainRefusal.Drop, ["Drop?"] },
        { MondainRefusal.Enter, ["Enter?"] },
        { MondainRefusal.Fire, ["Fire?"] },
        { MondainRefusal.Hyperjump, ["Hyperjump?"] },
        { MondainRefusal.Klimb, ["Klimb?"] },
        { MondainRefusal.Open, ["Open?"] },
        { MondainRefusal.Quit, ["Quit...is not allowed!"] },
        { MondainRefusal.Steal, ["Steal...he's watching,", "That would be foolish!"] },
        { MondainRefusal.Transact, ["Transact...Mondain will", "not negotiate!"] },
        { MondainRefusal.Unlock, ["Unlock?"] },
        { MondainRefusal.View, ["View?"] },
        { MondainRefusal.Xit, ["Xit?"] }
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void Refuse_PrintsItsLinesAndPlaysSoundOneAfterThem(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), loud: true);

        // Act.
        var action = encounter.Refuse(refusal);

        // Assert.
        action.ShouldBe(MondainAction.Refused);
        encounter.Messages.ShouldBe(lines);
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void Refuse_LeavesTheCursorOnTheEmptyRowBelowTheLines(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. 3b46 scrolls and returns the cursor to (1, 24) after each line.
        encounter.Log.ShouldBe([.. Enumerable.Repeat(string.Empty, 3 - lines.Length), .. lines, ""]);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void Refuse_StillTakesTheEnemyTurn(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange. 21f9 runs 19c8 and the enemy turn (186f) after every command.
        var encounter = Begin(new(4, 4), new(5, 4), active: true);

        // Act.
        encounter.Refuse(refusal);

        // Assert.
        encounter.Messages.ShouldBe([.. lines, "Attacked by Mondain!", "Hit! 23 damage!"]);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void Refuse_SetsTheGemLitFlagOnlyForHyperjump(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. Only the H stub at 2192 stores DS:0190.
        encounter.GemLit.ShouldBe(refusal == MondainRefusal.Hyperjump);
        lines.ShouldNotBeEmpty();
    }

    [Fact]
    public void Move_Floor_PrintsTheWordMovesThePlayerAndPlaysSoundFour()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), loud: true);

        // Act.
        var action = encounter.Move(OutDirection.South);

        // Assert. 0696 clears the old cell, writes tile 0x14 at the new one, then plays 4.
        action.ShouldBe(MondainAction.Moved);
        encounter.Messages.ShouldBe(["South"]);
        encounter.Player.ShouldBe(new MondainPosition(4, 5));
        encounter.TileAt(new(4, 4)).ShouldBe(MondainArena.Floor);
        encounter.TileAt(new(4, 5)).ShouldBe(MondainArena.PlayerTile);
        encounter.TakeSounds().ShouldBe([4]);
    }

    [Fact]
    public void Move_Wall_StaysPutAndPlaysSoundZeroWithoutAFlash()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), loud: true, wall: new(4, 3));

        // Act.
        var action = encounter.Move(OutDirection.North);

        // Assert.
        action.ShouldBe(MondainAction.Blocked);
        encounter.Player.ShouldBe(new MondainPosition(4, 4));
        encounter.TakeSounds().ShouldBe([0]);
        encounter.FlashSound.ShouldBeNull();
    }

    [Theory]
    [InlineData(OutDirection.West, 0, 4)]
    [InlineData(OutDirection.North, 4, 0)]
    public void Move_OffTheArenaEdge_Burns(
        OutDirection direction,
        int x,
        int y)
    {
        // Arrange. 0696 treats a destination outside 0 <= x < 19, 0 <= y < 9 as tile 2.
        var encounter = Begin(new(x, y), new(7, 7), loud: true);

        // Act.
        var action = encounter.Move(direction);

        // Assert. The burn takes Hits / 10 (here 10), plays 0 then 2 and keeps the player in place.
        action.ShouldBe(MondainAction.Burned);
        encounter.Messages.ShouldBe(["Burned! 10 damage!"]);
        encounter.TakeSounds().ShouldBe([0, 2]);
        encounter.Player.ShouldBe(new MondainPosition(x, y));
    }

    [Theory]
    [InlineData(OutDirection.East, 17, 4, 18, 4)]
    [InlineData(OutDirection.South, 4, 7, 4, 8)]
    public void Move_ToTheLastCellInsideTheArena_StepsAndTheNextStepBurns(
        OutDirection direction,
        int x,
        int y,
        int lastX,
        int lastY)
    {
        // Arrange. The limits are exclusive at 0x13 and 9.
        var encounter = Begin(new(x, y), new(10, 1));

        // Act.
        var first = encounter.Move(direction);
        var second = encounter.Move(direction);

        // Assert.
        first.ShouldBe(MondainAction.Moved);
        second.ShouldBe(MondainAction.Burned);
        encounter.Player.ShouldBe(new MondainPosition(lastX, lastY));
    }

    [Fact]
    public void Move_Blocked_StillTakesTheEnemyTurn()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(5, 4), active: true, wall: new(4, 3));

        // Act.
        encounter.Move(OutDirection.North);

        // Assert.
        encounter.Messages.ShouldBe(["Blocked!", "Attacked by Mondain!", "Hit! 23 damage!"]);
    }

    [Fact]
    public void Move_Burn_PrintsOneLineAndTheCursorReturnsToTheEmptyRow()
    {
        // Arrange.
        var encounter = Begin(new(6, 4), new(7, 4));

        // Act.
        encounter.Move(OutDirection.East);

        // Assert. "Burned! " (30f2), the number, then " damage!" through 3b46.
        encounter.Log.ShouldBe(["", "", "Burned! 10 damage!", ""]);
    }

    private static MondainSession Begin(
        MondainPosition player,
        MondainPosition boss,
        bool loud = false,
        bool active = false,
        MondainPosition? wall = null)
    {
        byte[] record = MondainTests.Player(100, 800);
        if (loud)
        {
            MondainTests.Word(record, SoundFlag, 1);
        }

        return MondainMessageTests.Begin(player, boss, 800, record, active: active, wall: wall);
    }
}
