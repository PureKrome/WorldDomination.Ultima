namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionGroupsTests;

public sealed class OfTests
{
    [Theory]
    [InlineData("gameDirectory")]
    [InlineData("video")]
    [InlineData("windowSize")]
    [InlineData("fullscreen")]
    [InlineData("scaling")]
    [InlineData("aspect")]
    [InlineData("volume")]
    [InlineData("mute")]
    public void Of_GivenAStartupOrDisplayOption_ShouldPutItInTheMainGamePage(string id) => OptionGroups.Of(id).ShouldBe(OptionGroup.MainGame);

    [Theory]
    [InlineData("dungeonMap")]
    [InlineData("fixRaceShift")]
    [InlineData("somethingNew")]
    public void Of_GivenAnyOtherOption_ShouldPutItInTheInGamePage(string id) => OptionGroups.Of(id).ShouldBe(OptionGroup.InGame);

    [Fact]
    public void Of_GivenEveryUltimaTwoOption_ShouldPlaceItInAGroupWithTheWindowOptionsInTheMainPage()
    {
        var byGroup = UltimaTwoOptions.Descriptor.Options.GroupBy(option => OptionGroups.Of(option.Id)).ToDictionary(g => g.Key, g => g.Select(o => o.Id).ToList());

        byGroup[OptionGroup.MainGame].ShouldBe(["windowSize", "fullscreen", "scaling", "aspect"]);
        byGroup[OptionGroup.InGame].Count.ShouldBe(17);
    }
}
