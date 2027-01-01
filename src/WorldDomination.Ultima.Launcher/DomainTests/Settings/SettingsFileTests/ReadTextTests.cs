namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class ReadTextTests
{
    [Fact]
    public void ReadText_GivenAMissingFileNoPathOrADirectory_ShouldReturnNull()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Combine("dir"));

        // Act and assert.
        new SettingsFile(null).ReadText().ShouldBeNull();
        new SettingsFile(temp.Combine("none.json")).ReadText().ShouldBeNull();
        new SettingsFile(temp.Combine("dir")).ReadText().ShouldBeNull();
    }
}
