namespace WorldDomination.Ultima.Two.DomainTests.Combat.CombatCuesTests;

public sealed class ForRingFieldTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ForRingField_GivenBurnedAndUnburnedFields_ShouldDrawTheDiscOnlyWhenBurned(bool burned, bool disc)
    {
        // Act.
        var cue = CombatCues.ForRingField(burned);

        // Assert.
        cue.Sound.ShouldBe(SpeakerSound.Sweep5ef2);
        cue.Flash.HasValue.ShouldBe(disc);
    }
}
