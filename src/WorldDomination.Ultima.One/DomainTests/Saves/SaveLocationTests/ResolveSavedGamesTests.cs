using static WorldDomination.Ultima.One.DomainTests.Saves.SaveLocationTests.SaveLocationFixture;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SaveLocationTests;

public sealed class ResolveSavedGamesTests
{
    [Fact]
    public void ResolveSavedGames_GivenAnAbsoluteFolder_ShouldAppendThePublisherAndGameFolders() =>
        SaveLocation.ResolveSavedGames(Root).ShouldBe(Path.Combine(Root, "World-Domination", "Ultima1"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void ResolveSavedGames_GivenAMissingOrRelativeFolder_ShouldBeNull(string? savedGames) => SaveLocation.ResolveSavedGames(savedGames).ShouldBeNull();
}
