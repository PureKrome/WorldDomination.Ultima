using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameSettingsEnhancementsTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"video\": \"cga\" }", false)]
    [InlineData("{ \"scrollHelmMap\": false }", false)]
    [InlineData("{ \"scrollHelmMap\": true }", true)]
    public void Enhancements_AreOffUnlessTheFileTurnsThemOn(string? json, bool expected)
    {
        // Arrange.
        var service = new GameSettingsService(new Store(json), "settings.json");

        // Act and assert.
        service.Enhancements.ScrollHelmMap.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"showTimePeriod\": true }", true)]
    [InlineData("{ \"showTimePeriod\": false }", false)]
    public void Enhancements_ShowTimePeriod_IsOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ShowTimePeriod.ShouldBe(expected);
    }

    [Fact]
    public void TrySaveEnhancements_KeepsShowTimePeriod()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowTimePeriod = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ShowTimePeriod.ShouldBeTrue();
    }

    [Fact]
    public void TrySaveEnhancements_KeepsTheFixSwitches_AndTrySaveBugsKeepsTheExtras()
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
    public void TrySaveEnhancements_AnExistingFileThatCannotBeRead_IsNeverReplaced()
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
    public void TrySaveEnhancements_WriteFails_ReportsItAndKeepsTheOldChoice()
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

    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"showMaps\": true }", true)]
    [InlineData("{ \"showMaps\": false }", false)]
    public void Enhancements_ShowMaps_IsOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ShowMaps.ShouldBe(expected);
    }

    [Fact]
    public void TrySaveEnhancements_KeepsShowMaps()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowMaps = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ShowMaps.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"conversationLog\": true }", true)]
    [InlineData("{ \"conversationLog\": false }", false)]
    public void Enhancements_ConversationLog_IsOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ConversationLog.ShouldBe(expected);
    }

    [Fact]
    public void TrySaveEnhancements_KeepsConversationLog()
    {
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");

        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ConversationLog = true }).ShouldBeNull();

        new GameSettingsService(new Store(store.Written), "settings.json").Enhancements.ConversationLog.ShouldBeTrue();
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
