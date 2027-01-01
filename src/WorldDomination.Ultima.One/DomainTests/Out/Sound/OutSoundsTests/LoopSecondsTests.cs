namespace WorldDomination.Ultima.One.DomainTests.Out.Sound.OutSoundsTests;

public sealed class LoopSecondsTests
{
    [Fact]
    public void LoopSeconds_GivenSteamDosboxCycles_ShouldBeFourMicroseconds()
    {
        // Arrange.
        // Act.
        double seconds = OutSounds.LoopSeconds;

        // Assert.
        seconds.ShouldBe(4e-6, 1e-12);
    }
}
