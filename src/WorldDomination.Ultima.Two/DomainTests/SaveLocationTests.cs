using Shouldly;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class SaveLocationTests
{
    [Fact]
    public void Resolve_AbsoluteFolder_AppendsTheGamesSavesFolder()
    {
        using var folder = new TempFolder();

        SaveLocation.Resolve(folder.Path).ShouldBe(Path.Combine(folder.Path, "WorldDomination.Ultima", "Two", "Saves"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void Resolve_MissingOrRelativeFolder_IsNull(string? localData) => SaveLocation.Resolve(localData).ShouldBeNull();

    [Fact]
    public void Resolve_NeverTouchesTheFileSystem()
    {
        using var folder = new TempFolder();

        _ = SaveLocation.Resolve(folder.Path);

        Directory.GetFileSystemEntries(folder.Path).ShouldBeEmpty();
    }

    [Fact]
    public void FileNames_SidecarIsThePlayerFileNamePlusJson()
    {
        SaveLocation.PlayerFileName.ShouldBe("PLAYER");
        SaveLocation.SidecarFileName.ShouldBe("PLAYER.json");
    }
}
