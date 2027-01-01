namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsTests;

public sealed class ExecutablePathOfTests
{
    [Fact]
    public void ExecutablePathOf_GivenNullGamesANullEntryOrABlank_ShouldReturnNull()
    {
        // Arrange.
        var nullEntry = LauncherSettings.TryParse("""{ "games": { "ultima1": null } }""");
        var blank = LauncherSettings.TryParse("""{ "games": { "ultima1": { "executablePath": "  " } } }""");

        // Act and assert.
        new LauncherSettings().ExecutablePathOf("ultima1").ShouldBeNull();
        nullEntry.ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBeNull();
        blank.ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBeNull();
        nullEntry.WithExecutablePath("ultima1", "x").ExecutablePathOf("ultima1").ShouldBe("x");
    }
}
