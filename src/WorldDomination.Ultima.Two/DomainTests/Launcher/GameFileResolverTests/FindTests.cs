namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameFileResolverTests;

public sealed class FindTests
{
    [Fact]
    public void Find_GivenADifferentCase_ShouldReturnTheRealName()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => [Path.Combine("d", "Ultimaii.exe"), Path.Combine("d", "OTHER")]);

        // Act.
        string? path = resolver.Find("d", "ULTIMAII.EXE");

        // Assert.
        path.ShouldBe(Path.Combine("d", "Ultimaii.exe"));
    }

    [Fact]
    public void Find_GivenNoMatch_ShouldReturnNull()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["OTHER"]);

        // Act and assert.
        resolver.Find("d", "PLAYER").ShouldBeNull();
    }

    [Fact]
    public void Find_GivenAMissingDirectory_ShouldReturnNull()
    {
        // Arrange.
        string missing = Path.Combine(Path.GetTempPath(), "u2-missing-" + Guid.NewGuid().ToString("N"));

        // Act and assert.
        GameFileResolver.Default.Find(missing, "PLAYER").ShouldBeNull();
    }

    [Fact]
    public void Find_GivenBlankArguments_ShouldThrow()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => []);

        // Act and assert.
        Should.Throw<ArgumentException>(() => resolver.Find(" ", "PLAYER"));
        Should.Throw<ArgumentException>(() => resolver.Find("d", " "));
    }

    [Fact]
    public void Find_GivenTwoCaseVariants_ShouldThrow()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["Player", "PLAYER"]);

        // Act.
        var exception = Record.Exception(() => resolver.Find("d", "player"));

        // Assert.
        exception.ShouldBeOfType<AmbiguousGameFileException>().Message.ShouldContain("PLAYER, Player");
    }
}
