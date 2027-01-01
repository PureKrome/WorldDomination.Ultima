using static WorldDomination.Ultima.One.DomainTests.Launcher.GameFileResolverTests.GameFileResolverFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.ProofOfPurchaseTests;

public sealed class FindMissingTests
{
    [Fact]
    public void FindMissing_GivenAnInjectedResolver_ShouldUseItInEveryConsumer()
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
