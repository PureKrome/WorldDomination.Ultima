namespace WorldDomination.Ultima.Two.DomainTests.Combat.CombatCuesTests;

public sealed class ForMonsterTurnTests
{
    [Fact]
    public void ForMonsterTurn_GivenThreeAttacksAndTwoHits_ShouldSwingEachTimeAndFlashTheDiscOnTheHits()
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
    public void ForMonsterTurn_GivenATurnThatDoesNotReachTheTail_ShouldHaveOnlyTheLoopsCues()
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
    public void ForMonsterTurn_GivenAResistedSpecial_ShouldStillInvertTheView()
    {
        // Arrange: the flash comes before the protective item is tested (0e84, then 0e92).
        var turn = new MonsterTurnResult(0, 0, 0, false, [new CombatEvent(CombatEventKind.SpecialResisted, 1, 0x34)]) { ReachedTail = true };

        // Act.
        var cues = CombatCues.ForMonsterTurn(turn);

        // Assert.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fc3, ScreenFlash.Inversion)]);
    }
}
