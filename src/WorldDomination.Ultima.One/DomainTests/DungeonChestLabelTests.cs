using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// What row 24 shows after a dungeon kill that finds no coins: 0953 prints "Thou dost find: " and 0761 prints nothing, so
/// bd65 leaves the prefix open with the cursor at column 1. Nothing else prints until the monsters act (8ac9, from 8ceb) and
/// then draw_dungeon_view (3750, from the main loop at 7751) names what it draws with ac0a; the first such print lands
/// over the prefix and every later one is on a row of its own.
/// </summary>
public sealed class DungeonChestLabelTests
{
    private const int CoinsOffset = 0x24, Thief = 2;

    [Fact]
    public void Kill_ChestVisibleAhead_LabelOverwritesThePrefixFromColumnOne()
    {
        // Arrange.
        var session = Arrange(run => run.Grid.SetItem((1, 3), DungeonLevel.Chest));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 3c13 prints "Chest" at column 1 over "Thou ".
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Chestdost find: "]);
        session.MessageRows[3].ShouldBe("");
    }

    [Fact]
    public void Kill_ChestUnderfoot_LabelOverwritesThePrefixFromColumnOne()
    {
        // Arrange.
        var session = Arrange(run => run.Grid.SetItem(run.Position, DungeonLevel.Chest));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 3911-3916: draw_chest runs for the cell underfoot.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Chestdost find: "]);
    }

    [Fact]
    public void Kill_NothingToDraw_LeavesThePrefixOpenWithTheCursorAtColumnOne()
    {
        // Arrange.
        var session = Arrange(_ => { });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!"]);
        session.MessageRows[3].ShouldBe("Thou dost find: ");
    }

    [Fact]
    public void Kill_VisibleMonsterAndChest_FirstLabelTakesTheOverwriteAndTheChestLabelIsItsOwnRow()
    {
        // Arrange. 3ba5 names the monster at depth 2 before 3c13 names the chest at depth 3, so draw order decides.
        var session = Arrange(run =>
        {
            run.Grid.SetMonster((1, 4), Thief);
            run.Grid.SetHits((1, 4), 14);
            run.Grid.SetItem((1, 3), DungeonLevel.Chest);
            run.Grid[1, 4] = DungeonCell.Open;
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Thiefdost find: ", "Chest"]);
    }

    [Fact]
    public void Kill_AdjacentMonsterActsBeforeTheView_ItsMessageTakesTheOverwriteAndTheChestLabelIsItsOwnRow()
    {
        // Arrange. 8ac9 runs before 3750: the attack's first print (873d: "Attacked by ") is the first text after bd65.
        var session = Arrange(run =>
        {
            run.Grid[2, 1] = DungeonCell.Open;
            run.Grid.SetMonster((2, 1), Thief);
            run.Grid.SetHits((2, 1), 14);
            run.Grid.SetItem((1, 3), DungeonLevel.Chest);
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Attacked by Thief!", "Missed!", "Chest"]);
    }

    private static OutSession Arrange(Action<DungeonRun> prepare)
    {
        byte[] record = DungeonDataFixture.Player();
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(CoinsOffset), 9999);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        var run = DungeonDataFixture.MonsterAhead(session, 0, 1);
        run.Grid[1, 3] = DungeonCell.Open;
        for (int x = 0; x < 11; x++)
        {
            for (int y = 0; y < 11; y++)
            {
                run.Grid.SetItem((x, y), 0);
            }
        }

        prepare(run);
        return session;
    }
}
