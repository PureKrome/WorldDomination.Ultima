namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.BannerRotationTests;

public sealed class TickTests
{
    [Fact]
    public void Tick_GivenTheRotationIsPaused_ShouldKeepTheCurrentBannerUntilResumed()
    {
        // Arrange.
        var rotation = new BannerRotation(["a", "b", "c"]);

        // Act.
        bool paused = rotation.TogglePause();
        string?[] whilePaused = [rotation.Tick(), rotation.Tick()];
        bool resumed = rotation.TogglePause();
        string? afterResume = rotation.Tick();

        // Assert.
        paused.ShouldBeTrue();
        whilePaused.ShouldBe(["a", "a"]);
        resumed.ShouldBeFalse();
        rotation.IsPaused.ShouldBeFalse();
        afterResume.ShouldBe("b");
    }
}
