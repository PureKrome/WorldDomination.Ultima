namespace WorldDomination.Ultima.Two.DomainTests.Saves.SaveLocationTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenAnAbsoluteFolder_ShouldAppendTheGamesSavesFolder()
    {
        using var folder = new TempFolder();

        SaveLocation.Resolve(folder.Path).ShouldBe(Path.Combine(folder.Path, "WorldDomination.Ultima", "Two", "Saves"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void Resolve_GivenAMissingOrRelativeFolder_ShouldReturnNull(string? localData) => SaveLocation.Resolve(localData).ShouldBeNull();

    [Fact]
    public void Resolve_GivenAnyFolder_ShouldNeverTouchTheFileSystem()
    {
        using var folder = new TempFolder();

        _ = SaveLocation.Resolve(folder.Path);

        Directory.GetFileSystemEntries(folder.Path).ShouldBeEmpty();
    }

    [Fact]
    public void Resolve_GivenASaveFolder_ShouldPutThePlayerAndSidecarFilesSideBySide()
    {
        using var folder = new TempFolder();
        string saves = SaveLocation.Resolve(folder.Path)!;

        string player = Path.Combine(saves, SaveLocation.PlayerFileName);
        string sidecar = Path.Combine(saves, SaveLocation.SidecarFileName);

        Path.GetDirectoryName(sidecar).ShouldBe(Path.GetDirectoryName(player));
        Path.GetFileName(player).ShouldBe("PLAYER");
        Path.GetFileName(sidecar).ShouldBe(Path.GetFileName(player) + ".json");
        sidecar.ShouldStartWith(folder.Path);
    }
}
