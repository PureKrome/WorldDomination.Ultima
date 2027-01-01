using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsEnhancementsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class TrySaveEnhancementsTests
{
    [Fact]
    public void TrySaveEnhancements_GivenSteadySoundOff_ShouldKeepIt()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { SteadySound = false }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.SteadySound.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveEnhancements_GivenShowTimePeriod_ShouldKeepIt()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowTimePeriod = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ShowTimePeriod.ShouldBeTrue();
    }

    [Fact]
    public void TrySaveEnhancements_GivenTheFixSwitches_ShouldKeepThemAndTrySaveBugsKeepTheExtras()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        service.TrySaveBugs(store, "settings.json", new OriginalBugs { FixRaceShift = true }).ShouldBeNull();
        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ScrollHelmMap = true }).ShouldBeNull();
        service.TrySaveBugs(store, "settings.json", new OriginalBugs { FixNameFirstByte = true }).ShouldBeNull();
        var reread = new GameSettingsService(new Store(store.Written), "settings.json");

        // Assert.
        reread.Enhancements.ScrollHelmMap.ShouldBeTrue();
        reread.Bugs.ShouldBe(new OriginalBugs { FixNameFirstByte = true });
    }

    [Fact]
    public void TrySaveEnhancements_GivenAnExistingFileThatCannotBeRead_ShouldNeverReplaceIt()
    {
        // Arrange.
        var store = new Store("{ nope");
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ScrollHelmMap = true });

        // Assert.
        problem.ShouldNotBeNull();
        store.Written.ShouldBeNull();
        service.Enhancements.ScrollHelmMap.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveEnhancements_GivenTheWriteFails_ShouldReportItAndKeepTheOldChoice()
    {
        // Arrange.
        var store = new Store(null) { Failure = new IOException("disk full") };
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ScrollHelmMap = true });

        // Assert.
        problem.ShouldNotBeNull().ShouldContain("disk full");
        service.Enhancements.ScrollHelmMap.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveEnhancements_GivenShowMaps_ShouldKeepIt()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowMaps = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ShowMaps.ShouldBeTrue();
    }

    [Fact]
    public void TrySaveEnhancements_GivenConversationLog_ShouldKeepIt()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ConversationLog = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ConversationLog.ShouldBeTrue();
    }
}
