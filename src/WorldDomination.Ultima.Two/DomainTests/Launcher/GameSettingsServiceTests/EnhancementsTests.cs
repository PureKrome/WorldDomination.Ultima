using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsEnhancementsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class EnhancementsTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"video\": \"cga\" }", false)]
    [InlineData("{ \"scrollHelmMap\": false }", false)]
    [InlineData("{ \"scrollHelmMap\": true }", true)]
    public void Enhancements_GivenAFile_ShouldBeOffUnlessTheFileTurnsThemOn(string? json, bool expected)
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
    public void Enhancements_GivenShowTimePeriod_ShouldBeOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ShowTimePeriod.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("{ \"video\": \"cga\" }", true)]
    [InlineData("{ \"steadySound\": true }", true)]
    [InlineData("{ \"steadySound\": false }", false)]
    public void Enhancements_GivenSteadySound_ShouldBeOnUnlessTheFileTurnsItOff(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.SteadySound.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"showMaps\": true }", true)]
    [InlineData("{ \"showMaps\": false }", false)]
    public void Enhancements_GivenShowMaps_ShouldBeOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ShowMaps.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("{ \"conversationLog\": true }", true)]
    [InlineData("{ \"conversationLog\": false }", false)]
    public void Enhancements_GivenConversationLog_ShouldBeOffUnlessTheFileTurnsItOn(string? json, bool expected)
    {
        new GameSettingsService(new Store(json), "settings.json").Enhancements.ConversationLog.ShouldBe(expected);
    }
}
