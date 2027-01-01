using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsBugsTestsBase;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class TrySaveBugsTests
{
    [Fact]
    public void TrySaveBugs_GivenOtherSettings_ShouldKeepThemAndAnswerTheNewSwitches()
    {
        // Arrange.
        string folder = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "u2-game"));
        var store = new Store((new GameSettings { GameDirectory = folder, Video = "cga" }).ToJson());
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveBugs(store, "settings.json", new OriginalBugs { FixNameFirstByte = true });

        // Assert.
        problem.ShouldBeNull();
        var written = GameSettings.TryParse(store.Written!)!;
        written.GameDirectory.ShouldBe(folder);
        written.Video.ShouldBe("cga");
        written.FixNameFirstByte.ShouldBe(true);
        written.FixRaceShift.ShouldBe(false);
        service.Bugs.FixNameFirstByte.ShouldBeTrue();
    }

    [Fact]
    public void TrySaveBugs_GivenEverySwitch_ShouldRoundTripThroughTheFile()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");
        var chosen = new OriginalBugs { FixRaceShift = true, FixNameFirstByte = true, FixShopCounterWrap = true, FixClericSisterTitle = true, FixPubBuyGossipRoll = true, FixDungeonDamageSum = true, FixDungeonSpawnOnPlayer = true, FixDungeonFrozenTimers = true, FixDungeonLadderSpell = true, FixDungeonOfferLevel = true, FixAttackSlotZero = true };

        // Act.
        string? problem = service.TrySaveBugs(store, "settings.json", chosen);
        var reread = new GameSettingsService(new Store(store.Written), "settings.json");

        // Assert.
        problem.ShouldBeNull();
        store.Written.ShouldNotBeNull().ShouldContain("fixShopCounterWrap");
        store.Written.ShouldNotBeNull().ShouldContain("fixClericSisterTitle");
        reread.Bugs.ShouldBe(chosen);
    }

    [Fact]
    public void TrySaveBugs_GivenOnlyTheShopCounter_ShouldLeaveTheOtherThreeOff()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        service.TrySaveBugs(store, "settings.json", new OriginalBugs { FixShopCounterWrap = true });
        var reread = new GameSettingsService(new Store(store.Written), "settings.json").Bugs;

        // Assert.
        reread.FixShopCounterWrap.ShouldBeTrue();
        reread.FixClericSisterTitle.ShouldBeFalse();
        reread.FixRaceShift.ShouldBeFalse();
        reread.FixNameFirstByte.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveBugs_GivenNoSettingsFolderOnThisSystem_ShouldSaySo()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, null);

        // Act.
        string? problem = service.TrySaveBugs(store, null, OriginalBugs.Faithful);

        // Assert.
        problem.ShouldNotBeNull();
        store.Written.ShouldBeNull();
    }

    [Fact]
    public void TrySaveBugs_GivenAnExistingFileThatCannotBeRead_ShouldNeverReplaceIt()
    {
        // Arrange.
        var store = new Store("{ nope");
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveBugs(store, "settings.json", OriginalBugs.Faithful);

        // Assert.
        problem.ShouldNotBeNull();
        store.Written.ShouldBeNull();
    }

    [Fact]
    public void TrySaveBugs_GivenTheWriteFails_ShouldReportItAndKeepTheOldSwitches()
    {
        // Arrange.
        var store = new Store(null) { Failure = new IOException("disk full") };
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveBugs(store, "settings.json", new OriginalBugs { FixRaceShift = true });

        // Assert.
        problem.ShouldNotBeNull().ShouldContain("disk full");
        service.Bugs.FixRaceShift.ShouldBeFalse();
    }
}
