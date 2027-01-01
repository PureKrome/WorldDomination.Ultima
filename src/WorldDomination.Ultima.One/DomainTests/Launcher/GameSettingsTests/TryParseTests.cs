namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsTests;

public sealed class TryParseTests
{
    [Fact]
    public void TryParse_GivenDisplayAndAudioOptions_ShouldReadThem()
    {
        // Act.
        var settings = GameSettings.TryParse("""{ "windowSize": "3x", "fullscreen": true, "scaling": "integer", "aspect": "square", "volume": 25, "mute": true }""");

        // Assert.
        settings.ShouldNotBeNull();
        settings.WindowSize.ShouldBe("3x");
        settings.Fullscreen.ShouldBe(true);
        settings.Scaling.ShouldBe("integer");
        settings.Aspect.ShouldBe("square");
        settings.Volume.ShouldBe(25);
        settings.Mute.ShouldBe(true);
    }

    [Fact]
    public void TryParse_GivenAnOldFileWithoutTheNewOptions_ShouldLeaveThemNull()
    {
        // Act.
        var settings = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        settings.ShouldNotBeNull();
        (settings.WindowSize, settings.Fullscreen, settings.Scaling, settings.Aspect, settings.Volume, settings.Mute).ShouldBe((null, null, null, null, null, null));
    }

    [Fact]
    public void TryParse_GivenNotebookOptions_ShouldReadThemAndDefaultToNull()
    {
        // Act.
        var on = GameSettings.TryParse("""{ "dungeonMap": true, "questLog": false }""");
        var old = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        on.ShouldNotBeNull();
        (on.DungeonMap, on.QuestLog).ShouldBe((true, false));
        old.ShouldNotBeNull();
        (old.DungeonMap, old.QuestLog).ShouldBe((null, null));
    }

    [Fact]
    public void TryParse_GivenCreationInfo_ShouldReadItAndDefaultToNull()
    {
        // Act.
        var on = GameSettings.TryParse("""{ "creationInfo": true }""");
        var old = GameSettings.TryParse("""{ "video": "cga" }""");

        // Assert.
        on.ShouldNotBeNull();
        on.CreationInfo.ShouldBe(true);
        old.ShouldNotBeNull();
        old.CreationInfo.ShouldBeNull();
    }
}
