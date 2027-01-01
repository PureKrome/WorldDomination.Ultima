using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsEnhancementsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class TrySaveDisplayTests
{
    [Fact]
    public void TrySaveDisplay_GivenTheChoices_ShouldKeepThemAndTheOtherSettings()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowMaps = true }).ShouldBeNull();
        service.TrySaveDisplay(store, "settings.json", new DisplaySettings { WindowScale = 2, Fullscreen = true, SquarePixels = true }).ShouldBeNull();
        var reread = new GameSettingsService(new Store(store.Written), "settings.json");

        // Assert.
        reread.Display.ShouldBe(new DisplaySettings { WindowScale = 2, Fullscreen = true, SquarePixels = true });
        reread.Enhancements.ShowMaps.ShouldBeTrue();
        service.Display.WindowScale.ShouldBe(2);
    }

    [Fact]
    public void TrySaveDisplay_GivenAnExistingFileThatCannotBeRead_ShouldNeverReplaceIt()
    {
        var store = new Store("{ nope");
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveDisplay(store, "settings.json", new DisplaySettings { Fullscreen = true }).ShouldNotBeNull();

        store.Written.ShouldBeNull();
        service.Display.ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void TrySaveDisplay_GivenTheWriteFails_ShouldReportItAndKeepTheOldChoice()
    {
        var store = new Store(null) { Failure = new IOException("disk full") };
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveDisplay(store, "settings.json", new DisplaySettings { Fullscreen = true }).ShouldNotBeNull().ShouldContain("disk full");

        service.Display.Fullscreen.ShouldBeFalse();
        Should.Throw<ArgumentNullException>(() => service.TrySaveDisplay(store, "settings.json", null!));
    }
}
