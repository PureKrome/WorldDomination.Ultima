namespace WorldDomination.Ultima.Two.DomainTests.Combat.CombatCuesTests;

public sealed class ForStrikeTests
{
    [Fact]
    public void ForStrike_GivenAHitToTheEast_ShouldDrawTheDiscOnTheTargetCellAroundTheHitSound()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, Direction.East, [new CombatEvent(CombatEventKind.MonsterHit, 2)]);

        // Assert: 2bc1, then 2be6, 2bf8.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0), new CombatCue(SpeakerSound.Sweep5ed7, ScreenFlash.DiscToward(Direction.East))]);
    }

    [Fact]
    public void ForStrike_GivenAMiss_ShouldOnlySwing()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, Direction.East, [new CombatEvent(CombatEventKind.PlayerMissed)]);

        // Assert.
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0)]);
    }

    [Fact]
    public void ForStrike_GivenATowerOrDungeon_ShouldDrawTheDiscOnThePlayer()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, null, [new CombatEvent(CombatEventKind.MonsterHit, 2)]);

        // Assert: 2e96 draws at stale scratch bytes; the owner chose the player's cell (U2-G12).
        cues.ShouldBe([new CombatCue(SpeakerSound.Sweep5fe0), new CombatCue(SpeakerSound.Sweep5ed7, ScreenFlash.PlayerDisc)]);
    }

    [Fact]
    public void ForStrike_GivenAMinaxHitWhileAlive_ShouldAddTheInvertedWarble()
    {
        // Act.
        var cues = CombatCues.ForStrike(SpeakerSound.Sweep5eac, SpeakerSound.Sweep5ed7, Direction.North,
            [new CombatEvent(CombatEventKind.MonsterHit, 2, 0x40), new CombatEvent(CombatEventKind.MinaxDisplaced, 2, 0x40)]);

        // Assert: 2c2a takes the disc away, then 2c38-2c3e invert around 5fa6.
        cues.Last().ShouldBe(new CombatCue(SpeakerSound.Sweep5fa6, ScreenFlash.Inversion));
        cues.Count.ShouldBe(3);
    }
}
