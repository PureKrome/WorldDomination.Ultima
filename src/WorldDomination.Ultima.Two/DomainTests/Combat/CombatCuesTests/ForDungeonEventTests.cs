namespace WorldDomination.Ultima.Two.DomainTests.Combat.CombatCuesTests;

public sealed class ForDungeonEventTests
{
    [Fact]
    public void ForDungeonEvent_GivenAHitAndASwing_ShouldInvertTheViewOnlyForTheHit()
    {
        // Assert: 1354 swings, 1368-136e invert around 5ef2.
        CombatCues.ForDungeonEvent(DungeonEventKind.Attacked).ShouldBe(new CombatCue(SpeakerSound.Sweep5eac));
        CombatCues.ForDungeonEvent(DungeonEventKind.Hit).ShouldBe(new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.Inversion));
    }
}
