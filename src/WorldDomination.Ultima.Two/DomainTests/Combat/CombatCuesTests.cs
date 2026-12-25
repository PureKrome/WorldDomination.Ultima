using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.DomainTests.Combat;

public sealed class CombatCuesTests
{
    [Theory]
    [InlineData(Direction.North, 0x90, 0x40)]
    [InlineData(Direction.South, 0x90, 0x60)]
    [InlineData(Direction.East, 0xa0, 0x50)]
    [InlineData(Direction.West, 0x80, 0x50)]
    public void DiscToward_EachDirection_IsOneCellFromThePlayer(Direction direction, int x, int y)
    {
        // Act.
        var flash = ScreenFlash.DiscToward(direction);

        // Assert: 523e picks one of the four constants 525e, 5267, 5270, 5279.
        flash.ShouldBe(new ScreenFlash(FlashShape.Disc, x, y));
    }

    [Fact]
    public void PlayerDisc_IsTheCentreCell()
    {
        // Assert: 5255 loads AX = 0x90, BX = 0x50.
        ScreenFlash.PlayerDisc.ShouldBe(new ScreenFlash(FlashShape.Disc, 0x90, 0x50));
    }

    [Fact]
    public void DiscRows_AreTheBitmapAt5288()
    {
        // Assert: 16 rows of 4 bytes, mirrored top to bottom and left to right, 0xff in the middle of the widest rows.
        var rows = ScreenFlash.DiscRows;
        rows.Length.ShouldBe(64);
        rows[..4].ToArray().ShouldBe(new byte[] { 0x00, 0x0f, 0xf0, 0x00 });
        rows[20..24].ToArray().ShouldBe(new byte[] { 0x3f, 0xff, 0xff, 0xfc });
        for (int row = 0; row < 8; row++)
        {
            rows.Slice(row * 4, 4).ToArray().ShouldBe(rows.Slice((15 - row) * 4, 4).ToArray());
        }
    }

    [Fact]
    public void ForMonsterTurn_ThreeAttacksTwoHits_SwingsEachTimeAndFlashesTheDiscOnTheHits()
    {
        // Arrange.
        var turn = new MonsterTurnResult(3, 2, 0x05, false, []) { ReachedTail = true };

        // Act.
        var cues = CombatCues.ForMonsterTurn(turn);

        // Assert: 0bb9 swings, then 0bc6, 0bc9, 0bcc for each hit.
        cues.ShouldBe(
        [
            new CombatCue(SpeakerSound.Sweep5eac),
            new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.PlayerDisc),
            new CombatCue(SpeakerSound.Sweep5eac),
            new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.PlayerDisc),
            new CombatCue(SpeakerSound.Sweep5eac)
        ]);
    }

    [Fact]
    public void ForMonsterTurn_ThatDoesNotReachTheTail_HasOnlyTheLoopsCues()
    {
        // Arrange: a special and Minax's strike, then death in the loop.
        var turn = new MonsterTurnResult(2, 2, 0, true,
        [
            new CombatEvent(CombatEventKind.SpecialAttack, 1, 0x34),
            new CombatEvent(CombatEventKind.MinaxStrike, 3, 0x40)
        ]);

        // Act.
        var cues = CombatCues.ForMonsterTurn(turn);

        // Assert: 0e84-0e8a (inversion around 5fc3) and 0fb2-0fb8 (disc around 5ef2).
        cues.ShouldBe(
        [
            new CombatCue(SpeakerSound.Sweep5fc3, ScreenFlash.Inversion),
            new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.PlayerDisc)
        ]);
    }

    [Fact]
    public void ForMonsterTurn_AResistedSpecial_StillInvertsTheView()
    {
        // Arrange: the flash comes before the protective item is tested (0e84, then 0e92).
        var turn = new MonsterTurnResult(0, 0, 0, false, [new CombatEvent(CombatEventKind.SpecialResisted, 1, 0x34)]) { ReachedTail = true };

        // Act.
        var cues = CombatCues.ForMonsterTurn(turn);

        // Assert.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fc3, ScreenFlash.Inversion)]);
    }

    [Fact]
    public void ForStrike_AHitToTheEast_DrawsTheDiscOnTheTargetCellAroundTheHitSound()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, Direction.East, [new CombatEvent(CombatEventKind.MonsterHit, 2)]);

        // Assert: 2bc1, then 2be6, 2bf8.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0), new CombatCue(SpeakerSound.Sweep5ed7, ScreenFlash.DiscToward(Direction.East))]);
    }

    [Fact]
    public void ForStrike_AMiss_OnlySwings()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, Direction.East, [new CombatEvent(CombatEventKind.PlayerMissed)]);

        // Assert.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0)]);
    }

    [Fact]
    public void ForStrike_InATowerOrDungeon_DrawsTheDiscOnThePlayer()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, null, [new CombatEvent(CombatEventKind.MonsterHit, 2)]);

        // Assert: 2e96 draws at stale scratch bytes; the owner chose the player's cell (U2-G12).
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0), new CombatCue(SpeakerSound.Sweep5ed7, ScreenFlash.PlayerDisc)]);
    }

    [Fact]
    public void ForStrike_MinaxHitAndAlive_AddsTheInvertedWarble()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5eac, SpeakerSound.Sweep5ed7, Direction.North,
            [new CombatEvent(CombatEventKind.MonsterHit, 2, 0x40), new CombatEvent(CombatEventKind.MinaxDisplaced, 2, 0x40)]);

        // Assert: 2c2a takes the disc away, then 2c38-2c3e invert around 5fa6.
        cues.Last().ShouldBe(new CombatCue(SpeakerSound.Sweep5fa6, ScreenFlash.Inversion));
        cues.Count.ShouldBe(3);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ForRingField_DrawsTheDiscOnlyWhenBurned(bool burned, bool disc)
    {
        // Act.
        var cue = CombatCues.ForRingField(burned);

        // Assert.
        cue.Sound.ShouldBe(SpeakerSound.Sweep5ef2);
        cue.Flash.HasValue.ShouldBe(disc);
    }

    [Fact]
    public void ForDungeonEvent_AHit_InvertsTheViewAndASwingDoesNot()
    {
        // Assert: 1354 swings, 1368-136e invert around 5ef2.
        CombatCues.ForDungeonEvent(DungeonEventKind.Attacked).ShouldBe(new CombatCue(SpeakerSound.Sweep5eac));
        CombatCues.ForDungeonEvent(DungeonEventKind.Hit).ShouldBe(new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.Inversion));
    }
}
