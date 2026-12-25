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
    public void Resolve_PlayerAndSidecarFilesLiveSideBySideInTheSaveFolder()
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

    [Fact]
    public void ResolveSavedGames_AbsoluteFolder_AppendsThePublisherAndGameFolders()
    {
        using var folder = new TempFolder();

        SaveLocation.ResolveSavedGames(folder.Path).ShouldBe(Path.Combine(folder.Path, "World-Domination", "Ultima2"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void ResolveSavedGames_MissingOrRelativeFolder_IsNull(string? savedGames) => SaveLocation.ResolveSavedGames(savedGames).ShouldBeNull();

    [Fact]
    public void Current_OnWindows_IsUnderTheSavedGamesKnownFolder()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string? current = SaveLocation.Current();

        current.ShouldNotBeNull();
        Path.IsPathFullyQualified(current).ShouldBeTrue();
        current.ShouldEndWith(Path.Combine("World-Domination", "Ultima2"));
        current.ShouldNotContain("AppData");
    }
}
