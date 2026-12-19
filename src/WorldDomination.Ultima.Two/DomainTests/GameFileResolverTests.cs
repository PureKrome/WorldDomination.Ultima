using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameFileResolverTests
{
    [Fact]
    public void Find_DifferentCase_ReturnsTheRealName()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => [Path.Combine("d", "Ultimaii.exe"), Path.Combine("d", "OTHER")]);

        // Act.
        string? path = resolver.Find("d", "ULTIMAII.EXE");

        // Assert.
        path.ShouldBe(Path.Combine("d", "Ultimaii.exe"));
    }

    [Fact]
    public void Find_NoMatch_ReturnsNull()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["OTHER"]);

        // Act and assert.
        resolver.Find("d", "PLAYER").ShouldBeNull();
    }

    [Fact]
    public void Find_MissingDirectory_ReturnsNull()
    {
        // Arrange.
        string missing = Path.Combine(Path.GetTempPath(), "u2-missing-" + Guid.NewGuid().ToString("N"));

        // Act and assert.
        GameFileResolver.Default.Find(missing, "PLAYER").ShouldBeNull();
    }

    [Fact]
    public void Find_BlankArguments_Throw()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => []);

        // Act and assert.
        Should.Throw<ArgumentException>(() => resolver.Find(" ", "PLAYER"));
        Should.Throw<ArgumentException>(() => resolver.Find("d", " "));
    }

    [Fact]
    public void Find_TwoCaseVariants_Throws()
    {
        // Arrange.
        var resolver = new GameFileResolver(_ => ["Player", "PLAYER"]);

        // Act.
        var exception = Record.Exception(() => resolver.Find("d", "player"));

        // Assert.
        exception.ShouldBeOfType<AmbiguousGameFileException>().Message.ShouldContain("PLAYER, Player");
    }
}
