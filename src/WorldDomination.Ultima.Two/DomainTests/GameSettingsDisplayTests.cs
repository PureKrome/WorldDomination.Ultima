using WorldDomination.Ultima.Two.Domain.Display;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameSettingsDisplayTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("{ \"video\": \"cga\" }")]
    [InlineData("{ \"windowSize\": \"9x\", \"scaling\": \"stretch\", \"aspect\": \"8:5\", \"fullscreen\": false }")]
    public void Display_NothingSavedOrBadValues_IsTheDefault(string? json) =>
        new GameSettingsService(new Store(json), "settings.json").Display.ShouldBe(new GameDisplay());

    [Fact]
    public void Display_ReadsTheFourKeys()
    {
        // Arrange.
        const string json = "{ \"windowSize\": \"2x\", \"fullscreen\": true, \"scaling\": \"integer\", \"aspect\": \"square\" }";

        // Act and assert.
        new GameSettingsService(new Store(json), "settings.json").Display
            .ShouldBe(new GameDisplay { WindowSize = "2x", Fullscreen = true, Scaling = "integer", Aspect = "square" });
    }

    [Fact]
    public void TrySaveDisplay_KeepsTheChoicesAndTheOtherSettings()
    {
        // Arrange.
        var store = new Store("{ \"scrollHelmMap\": true }");
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveDisplay(store, "settings.json", new GameDisplay { WindowSize = "4x", Fullscreen = true });
        var reread = new GameSettingsService(new Store(store.Written), "settings.json");

        // Assert.
        problem.ShouldBeNull();
        reread.Display.ShouldBe(new GameDisplay { WindowSize = "4x", Fullscreen = true });
        reread.Enhancements.ShouldBe(new GameEnhancements { ScrollHelmMap = true });
        store.Written.ShouldNotBeNull().ShouldContain("\"windowSize\": \"4x\"");
    }

    [Fact]
    public void TrySaveEnhancements_KeepsTheWindowOptions()
    {
        // Arrange.
        var store = new Store(null);
        var service = new GameSettingsService(store, "settings.json");
        service.TrySaveDisplay(store, "settings.json", new GameDisplay { Aspect = "square" }).ShouldBeNull();

        // Act.
        service.TrySaveEnhancements(store, "settings.json", new GameEnhancements { ShowMaps = true }).ShouldBeNull();

        // Assert.
        new GameSettingsService(new Store(store.Written), "settings.json").Display.Aspect.ShouldBe("square");
    }

    [Fact]
    public void TrySaveDisplay_AnExistingFileThatCannotBeRead_IsNeverReplaced()
    {
        // Arrange.
        var store = new Store("{ nope");
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveDisplay(store, "settings.json", new GameDisplay { Fullscreen = true });

        // Assert.
        problem.ShouldNotBeNull();
        store.Written.ShouldBeNull();
        service.Display.ShouldBe(new GameDisplay());
    }

    [Fact]
    public void TrySaveDisplay_WriteFails_ReportsItAndKeepsTheOldChoice()
    {
        // Arrange.
        var store = new Store(null) { Failure = new IOException("disk full") };
        var service = new GameSettingsService(store, "settings.json");

        // Act.
        string? problem = service.TrySaveDisplay(store, "settings.json", new GameDisplay { Fullscreen = true });

        // Assert.
        problem.ShouldNotBeNull().ShouldContain("disk full");
        service.Display.Fullscreen.ShouldBeFalse();
    }

    [Fact]
    public void TrySaveDisplay_NullDisplay_Throws()
    {
        var store = new Store(null);
        Should.Throw<ArgumentNullException>(() => new GameSettingsService(store, "settings.json").TrySaveDisplay(store, "settings.json", null!));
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
