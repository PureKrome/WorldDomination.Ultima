using WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</para>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>
/// The refused-command stubs 1194-124e (each a call to refuse, 117e, from the table at CS:20b1) and the move
/// command 0696, row by row: text, sound, gem-lit flag, turn consumption and the cursor.
/// </para>
/// <para>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class MoveTests
{
    [Fact]
    public void Move_GivenThePlayerBurnsAgainstTheBossWithSoundOn_ShouldFlashDuringSoundTwo()
    {
        // Arrange. 4031 ... 053d(2) ... 3ff9 wraps the damage sound.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x38, 1);
        var encounter = MondainMessageFixture.Begin(new(6, 4), new(7, 4), 800, player);

        // Act.
        encounter.Move(Domain.Out.OutDirection.East);

        // Assert.
        encounter.FlashSound.ShouldBe(2);
    }

    [Fact]
    public void Move_GivenThePlayerBurnsAgainstTheBossWithSoundOff_ShouldHaveNoVisibleFlash()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(6, 4), new(7, 4), 800);

        // Act.
        encounter.Move(Domain.Out.OutDirection.East);

        // Assert.
        encounter.FlashSound.ShouldBeNull();
    }

    [Fact]
    public void Move_GivenTheTargetIsFloor_ShouldPrintTheDirectionWord()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.Messages.ShouldBe(["West"]);
    }

    [Fact]
    public void Move_GivenTheTargetIsAWall_ShouldPrintBlocked()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 4), 800, wall: new(3, 4));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.Messages.ShouldBe(["Blocked!"]);
    }

    [Fact]
    public void Move_GivenTheTargetIsTheBoss_ShouldPrintBurnedWithTheDamageNumber()
    {
        // Arrange. 0696 burns for Hits/10 (here 40), at least 1.
        var encounter = MondainMessageFixture.Begin(new(6, 4), new(7, 4), 800, health: 400);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Messages[0].ShouldBe("Burned! 40 damage!");
    }

    [Fact]
    public void Move_GivenThePlayerMovesNextToTheGem_ShouldWakeMondainOnceAndLightTheGem()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(11, 4), new(2, 2), 800);

        // Act.
        encounter.Move(OutDirection.East);
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.GemLit.ShouldBeTrue();
        encounter.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Move_GivenThePlayerHealthRunsOut_ShouldPrintThouArtDead()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(6, 4), new(7, 4), 800, health: 1);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.Messages.ShouldBe(["Burned! 1 damage!", "THOU ART DEAD!"]);
    }

    [Fact]
    public void Move_GivenAFloorCell_ShouldPrintTheWordMoveThePlayerAndPlaySoundFour()
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(7, 7), loud: true);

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
    public void Move_GivenAWallCell_ShouldStayPutAndPlaySoundZeroWithoutAFlash()
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(7, 7), loud: true, wall: new(4, 3));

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
    public void Move_GivenTheTargetIsOffTheArenaEdge_ShouldBurn(
        OutDirection direction,
        int x,
        int y)
    {
        // Arrange. 0696 treats a destination outside 0 <= x < 19, 0 <= y < 9 as tile 2.
        var encounter = MondainRefusalFixture.Begin(new(x, y), new(7, 7), loud: true);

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
    public void Move_GivenTheTargetIsTheLastCellInsideTheArena_ShouldStepAndTheNextStepShouldBurn(
        OutDirection direction,
        int x,
        int y,
        int lastX,
        int lastY)
    {
        // Arrange. The limits are exclusive at 0x13 and 9.
        var encounter = MondainRefusalFixture.Begin(new(x, y), new(10, 1));

        // Act.
        var first = encounter.Move(direction);
        var second = encounter.Move(direction);

        // Assert.
        first.ShouldBe(MondainAction.Moved);
        second.ShouldBe(MondainAction.Burned);
        encounter.Player.ShouldBe(new MondainPosition(lastX, lastY));
    }

    [Fact]
    public void Move_GivenABlockedMove_ShouldStillTakeTheEnemyTurn()
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(5, 4), active: true, wall: new(4, 3));

        // Act.
        encounter.Move(OutDirection.North);

        // Assert.
        encounter.Messages.ShouldBe(["Blocked!", "Attacked by Mondain!", "Hit! 23 damage!"]);
    }

    [Fact]
    public void Move_GivenTheMoveBurns_ShouldPrintOneLineAndReturnTheCursorToTheEmptyRow()
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(6, 4), new(7, 4));

        // Act.
        encounter.Move(OutDirection.East);

        // Assert. "Burned! " (30f2), the number, then " damage!" through 3b46.
        encounter.Log.ShouldBe(["", "", "Burned! 10 damage!", ""]);
    }

    [Fact]
    public void Move_GivenTheHealthRunsOutInABurn_ShouldProvideTheDefeatBoxAndKeepTheLossHold()
    {
        // Arrange.
        var encounter = MondainScreenFixture.Start(new(6, 4), new(7, 4), health: 1);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.DefeatDialog.Runs.Count.ShouldBe(3);
    }

    [Fact]
    public void Move_GivenAFloorCell_ShouldPlayTheStepSound()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBe([4]);
    }

    [Fact]
    public void Move_GivenAWallCell_ShouldPlaySoundZero()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7), wall: new(3, 4));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBe([0]);
    }

    [Fact]
    public void Move_GivenTheBossCell_ShouldBurnWithSoundZeroThenTwo()
    {
        // Arrange.
        var encounter = Loud(new(6, 4), new(7, 4));

        // Act.
        encounter.Move(OutDirection.East);

        // Assert. 0696 plays 0 before "Burned!" and 2 after the damage line.
        encounter.TakeSounds().ShouldBe([0, 2]);
    }

    [Fact]
    public void Move_GivenArenaCellsAndTheBoss_ShouldUpdateFloorBlockWallsAndBurn()
    {
        // Arrange.
        var exe = Fixture(
            new(1, 3),
            new(2, 3),
            800);
        Tile(exe, new(1, 2), 1);
        var encounter = MondainFixture.Start(exe, MondainFixture.Player(101, 800));

        // Act.
        var wall = encounter.Move(OutDirection.North);
        var boss = encounter.Move(OutDirection.East);
        var move = encounter.Move(OutDirection.West);
        var edge = encounter.Move(OutDirection.West);

        // Assert.
        wall.ShouldBe(MondainAction.Blocked);
        boss.ShouldBe(MondainAction.Burned);
        move.ShouldBe(MondainAction.Moved);
        edge.ShouldBe(MondainAction.Burned);
        encounter.Player.ShouldBe(new(0, 3));
        encounter.TileAt(new(1, 3)).ShouldBe((byte)0);
        encounter.TileAt(new(0, 3)).ShouldBe((byte)20);
        encounter.Health.ShouldBe(82);
        encounter.IsActive.ShouldBeFalse();
    }
}
