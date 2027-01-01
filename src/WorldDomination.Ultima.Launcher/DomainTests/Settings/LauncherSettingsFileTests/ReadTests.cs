namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsFileTests;

public sealed class ReadTests
{
    [Fact]
    public void Read_GivenForgivingText_ShouldAcceptCommentsTrailingCommasAndAnyCase()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ // mine\n \"GAMES\": { \"ultima1\": { \"ExecutablePath\": \"x\", }, }, }");

        // Act.
        var read = new LauncherSettingsFile(path).Read();

        // Assert.
        read.ExecutablePathOf("ultima1").ShouldBe("x");
    }
}
