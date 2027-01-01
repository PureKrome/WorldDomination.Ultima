using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsEnhancementsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class DisplayTests
{
    [Fact]
    public void Display_GivenNoDisplaySettings_ShouldBeTheFaithfulLookUnlessTheFileSaysOtherwise()
    {
        new GameSettingsService(new Store(null), "settings.json").Display.ShouldBe(new DisplaySettings());
        new GameSettingsService(new Store("{ \"windowSize\": \"4x\", \"fullscreen\": true, \"scaling\": \"integer\", \"aspect\": \"square\" }"), "settings.json").Display
            .ShouldBe(new DisplaySettings { WindowScale = 4, Fullscreen = true, IntegerScaling = true, SquarePixels = true });
    }

    [Fact]
    public void Display_GivenAnUnknownValue_ShouldBeTheDefaultAndStillUseTheFile()
    {
        var service = new GameSettingsService(new Store("{ \"windowSize\": \"9x\", \"scaling\": \"stretch\", \"fixRaceShift\": true }"), "settings.json");

        service.LoadFailed.ShouldBeFalse();
        service.Display.ShouldBe(new DisplaySettings());
        service.Bugs.FixRaceShift.ShouldBeTrue();
    }
}
