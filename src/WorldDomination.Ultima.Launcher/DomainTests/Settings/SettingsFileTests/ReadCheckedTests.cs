namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class ReadCheckedTests
{
    [Fact]
    public void ReadChecked_GivenMissingCorruptAndGoodFiles_ShouldReportUnreadableOnlyForCorrupt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string good = temp.Combine("good.json");
        string bad = temp.Combine("bad.json");
        File.WriteAllText(good, "{\"gameDirectory\":\"x\"}");
        File.WriteAllText(bad, "nope");

        // Act.
        var missing = new SettingsFile(temp.Combine("none.json")).ReadChecked();
        var goodResult = new SettingsFile(good).ReadChecked();
        var badResult = new SettingsFile(bad).ReadChecked();
        var noPath = new SettingsFile(null).ReadChecked();

        // Assert.
        missing.Unreadable.ShouldBeFalse();
        noPath.Unreadable.ShouldBeFalse();
        goodResult.Unreadable.ShouldBeFalse();
        goodResult.Settings.GameDirectory.ShouldBe("x");
        badResult.Unreadable.ShouldBeTrue();
    }
}
