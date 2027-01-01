namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionGroupsTests;

public sealed class TitleTests
{
    [Fact]
    public void Title_GivenEachPage_ShouldNameThePage()
    {
        OptionGroups.Title(OptionGroup.MainGame).ShouldBe("Main game settings");
        OptionGroups.Title(OptionGroup.InGame).ShouldBe("In-game settings");
        OptionGroups.Summary(OptionGroup.MainGame).ShouldNotBeNullOrWhiteSpace();
        OptionGroups.Summary(OptionGroup.InGame).ShouldNotBeNullOrWhiteSpace();
    }
}
