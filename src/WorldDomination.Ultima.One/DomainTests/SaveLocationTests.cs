using Shouldly;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SaveLocationTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "u1-save-location-tests"));

    [Fact]
    public void ResolveSavedGames_AbsoluteFolder_AppendsThePublisherAndGameFolders() =>
        SaveLocation.ResolveSavedGames(Root).ShouldBe(Path.Combine(Root, "World-Domination", "Ultima1"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void ResolveSavedGames_MissingOrRelativeFolder_IsNull(string? savedGames) => SaveLocation.ResolveSavedGames(savedGames).ShouldBeNull();

    [Fact]
    public void Resolve_AbsoluteFolder_AppendsTheGamesSavesFolder() =>
        SaveLocation.Resolve(Root).ShouldBe(Path.Combine(Root, "WorldDomination.Ultima", "One", "Saves"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void Resolve_MissingOrRelativeFolder_IsNull(string? localData) => SaveLocation.Resolve(localData).ShouldBeNull();

    [Fact]
    public void Resolve_NeverTouchesTheFileSystem()
    {
        _ = SaveLocation.ResolveSavedGames(Root);
        _ = SaveLocation.Resolve(Root);

        Directory.Exists(Root).ShouldBeFalse();
    }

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
        current.ShouldEndWith(Path.Combine("World-Domination", "Ultima1"));
        current.ShouldNotContain("AppData");
    }
}
