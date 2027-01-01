namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsFileTests;

public sealed class ReadCheckedTests
{
    [Fact]
    public void ReadChecked_GivenMissingNoPathCorruptAndGoodFiles_ShouldReportUnreadableOnlyForCorrupt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string good = temp.Combine("good.json");
        string bad = temp.Combine("bad.json");
        File.WriteAllText(good, """{ "games": { "ultima1": { "executablePath": "x" } } }""");
        File.WriteAllText(bad, "nope");

        // Act.
        var missing = new LauncherSettingsFile(temp.Combine("none.json")).ReadChecked();
        var noPath = new LauncherSettingsFile(null).ReadChecked();
        var goodResult = new LauncherSettingsFile(good).ReadChecked();
        var badResult = new LauncherSettingsFile(bad).ReadChecked();

        // Assert.
        missing.Unreadable.ShouldBeFalse();
        noPath.Unreadable.ShouldBeFalse();
        goodResult.Unreadable.ShouldBeFalse();
        goodResult.Settings.ExecutablePathOf("ultima1").ShouldBe("x");
        badResult.Unreadable.ShouldBeTrue();
        badResult.Settings.ExecutablePathOf("ultima1").ShouldBeNull();
    }

    [Fact]
    public void ReadChecked_GivenThePathIsADirectory_ShouldCountAsMissing()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);

        // Act and assert. A directory is not a file, so it counts as missing and the later save fails with a reason.
        new LauncherSettingsFile(path).ReadChecked().Unreadable.ShouldBeFalse();
    }
}
