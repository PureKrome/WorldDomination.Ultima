namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class ReadTests
{
    [Fact]
    public void Read_GivenAMissingFile_ShouldReturnDefaults()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var file = new SettingsFile(temp.Combine("settings.json"));

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_GivenACorruptFile_ShouldReturnDefaultsAndNotChangeIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ not json");
        var file = new SettingsFile(path);

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
        File.ReadAllText(path).ShouldBe("{ not json");
    }

    [Fact]
    public void Read_GivenTheFileIsADirectory_ShouldReturnDefaults()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "x"), "x");
        var file = new SettingsFile(path);

        // Act.
        var read = file.Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_GivenNoPath_ShouldReturnDefaults()
    {
        // Arrange and act.
        var read = new SettingsFile(null).Read();

        // Assert.
        read.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Read_GivenAHandEditedFile_ShouldAcceptCommentsAndCase()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ // mine\n \"GameDirectory\": \"x\", }");

        // Act.
        var read = new SettingsFile(path).Read();

        // Assert.
        read.GameDirectory.ShouldBe("x");
    }
}
