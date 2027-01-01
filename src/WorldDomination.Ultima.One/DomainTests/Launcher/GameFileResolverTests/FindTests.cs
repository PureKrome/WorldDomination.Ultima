using static WorldDomination.Ultima.One.DomainTests.Launcher.GameFileResolverTests.GameFileResolverFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileResolverTests;

public sealed class FindTests
{
    [Theory]
    [InlineData("castle.16", "CASTLE.16")]
    [InlineData("Out.Exe", "OUT.EXE")]
    [InlineData("OUT.EXE", "OUT.EXE")]
    public void Find_GivenADifferentLetterCase_ShouldResolveTheRealName(string onDisk, string wanted)
    {
        // Arrange.
        var resolver = Over(onDisk, "other.bin");

        // Act.
        string? path = resolver.Find(Folder, wanted);

        // Assert.
        path.ShouldBe(Path.Combine(Folder, onDisk));
    }

    [Fact]
    public void Find_GivenNoMatchOrNoFolder_ShouldReturnNull()
    {
        // Arrange.
        var resolver = Over("MAP.BIN");

        // Act and assert.
        resolver.Find(Folder, "CASTLE.16").ShouldBeNull();
        resolver.Find(Path.Combine(Folder, "nowhere"), "MAP.BIN").ShouldBeNull();
    }

    [Fact]
    public void Find_GivenCaseVariantsOfOneName_ShouldThrowAnExplicitError()
    {
        // Arrange.
        var resolver = Over("Out.exe", "OUT.EXE", "gen.exe");

        // Act.
        var error = Should.Throw<AmbiguousGameFileException>(() => resolver.Find(Folder, "OUT.EXE"));

        // Assert.
        error.ShouldBeAssignableTo<IOException>();
        error.Message.ShouldContain("OUT.EXE: ambiguous file name");
        error.Candidates.ShouldBe(["OUT.EXE", "Out.exe"]);
        resolver.Find(Folder, "GEN.EXE").ShouldBe(Path.Combine(Folder, "gen.exe"));
    }

    [Fact]
    public void Find_GivenBlankArguments_ShouldThrow()
    {
        // Act and assert.
        Should.Throw<ArgumentException>(() => Over().Find(" ", "A.BIN"));
        Should.Throw<ArgumentException>(() => Over().Find(Folder, ""));
    }
}
