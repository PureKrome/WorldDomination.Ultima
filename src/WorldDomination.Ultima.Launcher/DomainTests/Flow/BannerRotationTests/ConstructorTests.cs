namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.BannerRotationTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenNullIds_ShouldThrow()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new BannerRotation(null!));
    }
}
