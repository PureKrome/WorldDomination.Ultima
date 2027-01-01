namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceWarpTests;

public sealed class TrailStepTests
{
    [Fact]
    public void TrailStep_GivenSteamDosboxCycles_ShouldBeTheCountedInstructionsAtTwoMicrosecondsEach()
    {
        // Arrange and act.
        var trail = SpaceWarp.TrailStep;
        var erase = SpaceWarp.EraseStep;

        // Assert: (40 * 121 + 600 + 40) and (40 * 199 + 600 + 40) instructions at 500,000 per second.
        trail.ShouldBe(TimeSpan.FromSeconds(5_480 / 500_000.0));
        erase.ShouldBe(TimeSpan.FromSeconds(8_600 / 500_000.0));
        SpaceWarp.Total.ShouldBe(trail * 201 + erase * 200);
    }
}
