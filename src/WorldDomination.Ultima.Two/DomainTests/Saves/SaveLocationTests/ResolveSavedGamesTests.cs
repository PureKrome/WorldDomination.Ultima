namespace WorldDomination.Ultima.Two.DomainTests.Saves.SaveLocationTests;

public sealed class ResolveSavedGamesTests
{
    [Fact]
    public void ResolveSavedGames_GivenAnAbsoluteFolder_ShouldAppendThePublisherAndGameFolders()
    {
        using var folder = new TempFolder();

        SaveLocation.ResolveSavedGames(folder.Path).ShouldBe(Path.Combine(folder.Path, "World-Domination", "Ultima2"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void ResolveSavedGames_GivenAMissingOrRelativeFolder_ShouldReturnNull(string? savedGames) => SaveLocation.ResolveSavedGames(savedGames).ShouldBeNull();
}
