using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GameFileResolverTests
{
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "fake-game");

    private static GameFileResolver Over(params string[] names) =>
        new(directory => directory == Folder ? names.Select(name => Path.Combine(directory, name)) : []);

    [Theory]
    [InlineData("castle.16", "CASTLE.16")]
    [InlineData("Out.Exe", "OUT.EXE")]
    [InlineData("OUT.EXE", "OUT.EXE")]
    public void Find_DifferentLetterCase_ResolvesTheRealName(string onDisk, string wanted)
    {
        // Arrange.
        var resolver = Over(onDisk, "other.bin");

        // Act.
        string? path = resolver.Find(Folder, wanted);

        // Assert.
        path.ShouldBe(Path.Combine(Folder, onDisk));
    }

    [Fact]
    public void Find_NoMatchOrNoFolder_ReturnsNull()
    {
        // Arrange.
        var resolver = Over("MAP.BIN");

        // Act and assert.
        resolver.Find(Folder, "CASTLE.16").ShouldBeNull();
        resolver.Find(Path.Combine(Folder, "nowhere"), "MAP.BIN").ShouldBeNull();
    }

    [Fact]
    public void Find_CaseVariantsOfOneName_ThrowsAnExplicitError()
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
    public void Find_BlankArguments_Throw()
    {
        // Act and assert.
        Should.Throw<ArgumentException>(() => Over().Find(" ", "A.BIN"));
        Should.Throw<ArgumentException>(() => Over().Find(Folder, ""));
    }

    [Fact]
    public void Default_ReadsTheRealDirectoryAndTreatsAMissingOneAsEmpty()
    {
        // Arrange.
        string directory = Directory.CreateTempSubdirectory("resolver-").FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(directory, "Castle.16"), []);

            // Act and assert.
            GameFileResolver.Default.Find(directory, "CASTLE.16").ShouldBe(Path.Combine(directory, "Castle.16"));
            GameFileResolver.Default.Find(Path.Combine(directory, "nowhere"), "CASTLE.16").ShouldBeNull();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Consumers_UseTheInjectedResolver()
    {
        // Arrange.
        var resolver = Over("ultima.exe", "Gen.Exe", "OUT.EXE", "Space.exe", "mondain.exe", "castle.4", "CASTLE.16");

        // Act and assert.
        ProofOfPurchase.FindMissing(Folder, resolver).ShouldBeEmpty();
        ProofOfPurchase.FindMissing(Folder, Over("Out.Exe")).ShouldBe(["ULTIMA.EXE", "GEN.EXE", "SPACE.EXE", "MONDAIN.EXE"]);
        LauncherAssets.CastleFilePath(Folder, VideoAdapter.Ega, resolver).ShouldBe(Path.Combine(Folder, "CASTLE.16"));
        LauncherAssets.CastleFilePath(Folder, VideoAdapter.Cga, resolver).ShouldBe(Path.Combine(Folder, "castle.4"));
        Should.Throw<FileNotFoundException>(() => LauncherAssets.CastleFilePath(Folder, VideoAdapter.Cga, Over()));
        Should.Throw<AmbiguousGameFileException>(() => GameFileInspection.Inspect(Folder, Over("MAP.BIN", "map.bin")));
        Should.Throw<AmbiguousGameFileException>(() => ProofOfPurchase.Require(Folder, Over("OUT.EXE", "out.exe")));
    }
}
