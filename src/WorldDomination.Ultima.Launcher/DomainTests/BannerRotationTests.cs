using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class BannerRotationTests
{
    [Fact]
    public void Advance_SeveralBanners_CyclesInOrderAndWraps()
    {
        // Arrange.
        var rotation = new BannerRotation(["a", "b", "c"]);

        // Act.
        string? first = rotation.Current;
        string?[] next = [rotation.Advance(), rotation.Advance(), rotation.Advance()];

        // Assert.
        rotation.Rotates.ShouldBeTrue();
        first.ShouldBe("a");
        next.ShouldBe(["b", "c", "a"]);
    }

    [Fact]
    public void Tick_Paused_KeepsTheCurrentBannerUntilResumed()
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

    [Fact]
    public void Advance_OneBanner_StaysOnItAndDoesNotRotate()
    {
        // Arrange.
        var rotation = new BannerRotation(["a"]);

        // Act.
        string? next = rotation.Advance();

        // Assert.
        rotation.Rotates.ShouldBeFalse();
        next.ShouldBe("a");
        rotation.Current.ShouldBe("a");
    }

    [Fact]
    public void Advance_NoBanners_ReturnsNull()
    {
        // Arrange.
        var rotation = new BannerRotation([]);

        // Act.
        string? next = rotation.Advance();

        // Assert.
        rotation.Rotates.ShouldBeFalse();
        next.ShouldBeNull();
        rotation.Current.ShouldBeNull();
    }

    [Fact]
    public void Constructor_NullIds_Throws()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new BannerRotation(null!));
    }
}
