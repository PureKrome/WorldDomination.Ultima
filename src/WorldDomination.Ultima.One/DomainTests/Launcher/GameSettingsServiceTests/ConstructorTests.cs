using System.Text.Json;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class ConstructorTests : GameSettingsTestsBase
{
    [Fact]
    public void Constructor_GivenACorruptFileOnDisk_ShouldLeaveItInPlace()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, "{ not json");

        // Act.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        File.ReadAllText(SettingsPath).ShouldBe("{ not json");
    }

    [Fact]
    public void Constructor_GivenAHandWrittenFile_ShouldBeForgiving()
    {
        // Arrange.
        string gameDirectory = Folder("Ultima I");
        string text = $$"""
            {
              // my copy
              "GameDirectory": {{JsonSerializer.Serialize(gameDirectory)}},
              "futureOption": 3,
            }
            """;

        // Act.
        var service = new GameSettingsService(new FakeStore { Text = text }, SettingsPath);

        // Assert.
        service.LoadFailed.ShouldBeFalse();
        service.Settings.GameDirectory.ShouldBe(gameDirectory);
    }
}
