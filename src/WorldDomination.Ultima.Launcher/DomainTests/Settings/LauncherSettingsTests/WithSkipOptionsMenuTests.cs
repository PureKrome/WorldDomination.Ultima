namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsTests;

public sealed class WithSkipOptionsMenuTests
{
    [Fact]
    public void WithSkipOptionsMenu_GivenASettingsFileWithUnknownKeys_ShouldRoundTripAndKeepThem()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("launcher", "settings.json");
        Directory.CreateDirectory(temp.Combine("launcher"));
        File.WriteAllText(path, """{ "theme": "dark", "games": { "ultima1": { "executablePath": "x", "extra": 7 }, "ultima4": { "a": 1 } } }""");
        var file = new LauncherSettingsFile(path);

        // Act.
        var saved = file.Save(file.Read().WithSkipOptionsMenu("ultima1", skip: true));
        var read = file.Read();
        string text = File.ReadAllText(path);

        // Assert.
        saved.ShouldBeOfType<SaveResult.Saved>();
        read.SkipOptionsMenuOf("ultima1").ShouldBeTrue();
        read.SkipOptionsMenuOf("ultima4").ShouldBeFalse();
        read.ExecutablePathOf("ultima1").ShouldBe("x");
        text.ShouldContain("\"skipOptionsMenu\": true");
        text.ShouldContain("\"theme\"");
        text.ShouldContain("\"extra\"");
        text.ShouldContain("\"ultima4\"");
    }

    [Fact]
    public void WithSkipOptionsMenu_GivenTheSkipIsTurnedOff_ShouldRemoveTheKey()
    {
        // Arrange.
        var on = new LauncherSettings().WithSkipOptionsMenu("ultima1", skip: true);

        // Act.
        var off = on.WithSkipOptionsMenu("ultima1", skip: false);

        // Assert.
        off.SkipOptionsMenuOf("ultima1").ShouldBeFalse();
        off.ToJson().ShouldNotContain("skipOptionsMenu");
        new LauncherSettings().SkipOptionsMenuOf("ultima1").ShouldBeFalse();
    }
}
