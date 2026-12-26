using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameSettingsBugsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "u2-settings-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Bugs_NoFile_IsFaithful()
    {
        // Arrange and act.
        var service = new GameSettingsService(new Store(null), "settings.json");

        // Assert.
        service.Bugs.ShouldBe(OriginalBugs.Faithful);
    }

    [Fact]
    public void Bugs_FileWithFixes_AreRead()
    {
        // Arrange.
        var service = new GameSettingsService(new Store("{ \"fixRaceShift\": true, \"fixNameFirstByte\": false }"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        bugs.FixRaceShift.ShouldBeTrue();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveBugs_KeepsTheOtherSettingsAndAnswersTheNewSwitches()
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
    public void Bugs_ShopAndClericFixes_AreRead()
    {
        // Arrange.
        var service = new GameSettingsService(new Store("{ \"fixShopCounterWrap\": true, \"fixClericSisterTitle\": true }"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        bugs.FixShopCounterWrap.ShouldBeTrue();
        bugs.FixClericSisterTitle.ShouldBeTrue();
        bugs.FixRaceShift.ShouldBeFalse();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }

    [Theory]
    [InlineData("fixDungeonDamageSum", nameof(OriginalBugs.FixDungeonDamageSum))]
    [InlineData("fixDungeonSpawnOnPlayer", nameof(OriginalBugs.FixDungeonSpawnOnPlayer))]
    [InlineData("fixDungeonFrozenTimers", nameof(OriginalBugs.FixDungeonFrozenTimers))]
    [InlineData("fixDungeonLadderSpell", nameof(OriginalBugs.FixDungeonLadderSpell))]
    [InlineData("fixDungeonOfferLevel", nameof(OriginalBugs.FixDungeonOfferLevel))]
    [InlineData("fixAttackSlotZero", nameof(OriginalBugs.FixAttackSlotZero))]
    public void Bugs_DungeonKey_TurnsOnItsOwnSwitchOnly(string key, string property)
    {
        // Arrange.
        var service = new GameSettingsService(new Store($"{{ \"{key}\": true }}"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        var on = typeof(OriginalBugs).GetProperties().Where(p => p.PropertyType == typeof(bool) && (bool)p.GetValue(bugs)!);
        on.Select(p => p.Name).ShouldBe([property]);
    }

    [Fact]
    public void TrySaveBugs_EverySwitch_RoundTripsThroughTheFile()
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
    public void TrySaveBugs_OnlyShopCounter_LeavesTheOtherThreeOff()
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
    public void TrySaveBugs_NoSettingsFolderOnThisSystem_SaysSo()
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
    public void TrySaveBugs_AnExistingFileThatCannotBeRead_IsNeverReplaced()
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
    public void TrySaveBugs_WriteFails_ReportsItAndKeepsTheOldSwitches()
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

    [Fact]
    public void FileSettingsStore_Write_CreatesTheFolderAndReplacesTheFile()
    {
        // Arrange.
        string path = Path.Combine(_folder, "nested", "settings.json");
        var store = new FileSettingsStore();

        // Act.
        store.Write(path, "{\"video\":\"cga\"}");
        store.Write(path, "{\"video\":\"cga\",\"fixRaceShift\":true}");

        // Assert.
        store.Read(path).ShouldBe("{\"video\":\"cga\",\"fixRaceShift\":true}");
        File.Exists(path + ".tmp").ShouldBeFalse();
    }

    private sealed class Store(string? text) : ISettingsStore, ISettingsWriter
    {
        public string? Written { get; private set; }

        public Exception? Failure { get; init; }

        public string? Read(string path) => text;

        public void Write(string path, string content)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Written = content;
        }
    }
}
