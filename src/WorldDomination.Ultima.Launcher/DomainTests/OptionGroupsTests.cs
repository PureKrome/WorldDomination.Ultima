using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class OptionGroupsTests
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
    public void Of_PutsStartupAndDisplayOptionsInTheMainGamePage(string id) => OptionGroups.Of(id).ShouldBe(OptionGroup.MainGame);

    [Theory]
    [InlineData("dungeonMap")]
    [InlineData("fixRaceShift")]
    [InlineData("somethingNew")]
    public void Of_PutsEverythingElseInTheInGamePage(string id) => OptionGroups.Of(id).ShouldBe(OptionGroup.InGame);

    [Fact]
    public void Of_PlacesEveryUltimaTwoOptionInAGroupWithTheWindowOptionsInTheMainPage()
    {
        var byGroup = UltimaTwoOptions.Descriptor.Options.GroupBy(option => OptionGroups.Of(option.Id)).ToDictionary(g => g.Key, g => g.Select(o => o.Id).ToList());

        byGroup[OptionGroup.MainGame].ShouldBe(["windowSize", "fullscreen", "scaling", "aspect"]);
        byGroup[OptionGroup.InGame].Count.ShouldBe(17);
    }

    [Fact]
    public void TitleAndSummary_NameEachPage()
    {
        OptionGroups.Title(OptionGroup.MainGame).ShouldBe("Main game settings");
        OptionGroups.Title(OptionGroup.InGame).ShouldBe("In-game settings");
        OptionGroups.Summary(OptionGroup.MainGame).ShouldNotBeNullOrWhiteSpace();
        OptionGroups.Summary(OptionGroup.InGame).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void UltimaTwoOptions_SteadySoundIsOnByDefault_AndShowSpeedIsOff()
    {
        UltimaTwoOptions.Descriptor.Find("steadySound")!.Default.ShouldBe(new OptionValue.Bool(true));
        UltimaTwoOptions.Descriptor.Find("showSpeed")!.Default.ShouldBe(new OptionValue.Bool(false));
    }
}
