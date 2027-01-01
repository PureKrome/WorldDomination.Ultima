namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.BannerRotationTests;

public sealed class AdvanceTests
{
    [Fact]
    public void Advance_GivenSeveralBanners_ShouldCycleInOrderAndWrap()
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
    public void Advance_GivenOneBanner_ShouldStayOnItAndNotRotate()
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
    public void Advance_GivenNoBanners_ShouldReturnNull()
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
}
