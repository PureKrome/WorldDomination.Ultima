namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsTests;

public sealed class WithExecutablePathTests
{
    [Fact]
    public void WithExecutablePath_GivenOtherGamesAndUnknownKeys_ShouldPreserveThem()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(
            path,
            """{ "theme": "dark", "games": { "ultima2": { "executablePath": "two", "note": 7 }, "ultima1": { "extra": true } } }""");
        var file = new LauncherSettingsFile(path);

        // Act.
        file.Save(file.Read().WithExecutablePath("ultima1", "one"));
        string text = File.ReadAllText(path);
        var read = file.Read();

        // Assert.
        read.ExecutablePathOf("ultima1").ShouldBe("one");
        read.ExecutablePathOf("ultima2").ShouldBe("two");
        text.ShouldContain("\"theme\"");
        text.ShouldContain("\"note\"");
        text.ShouldContain("\"extra\"");
    }

    [Fact]
    public void WithExecutablePath_GivenTheValueIsCleared_ShouldRemoveItButKeepTheGameEntry()
    {
        // Arrange.
        var settings = new LauncherSettings().WithExecutablePath("ultima1", "x");

        // Act.
        var cleared = settings.WithExecutablePath("ultima1", null);

        // Assert.
        cleared.ExecutablePathOf("ultima1").ShouldBeNull();
        cleared.Games.ShouldNotBeNull().ShouldContainKey("ultima1");
        settings.ExecutablePathOf("ultima1").ShouldBe("x");
    }
}
