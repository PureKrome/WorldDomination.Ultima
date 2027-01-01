using WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.FileSettingsStoreTests;

public sealed class ReadTests : GameSettingsTestsBase
{
    [Fact]
    public void Read_GivenASettingsFile_ShouldReadTheFileAndNeverChangeIt()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        string text = Json(Folder("saved"));
        File.WriteAllText(SettingsPath, text);

        // Act.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);
        service.ResolveGameDirectory(Folder("cli"), Folder("steam"));

        // Assert.
        service.Settings.GameDirectory.ShouldBe(Folder("saved"));
        File.ReadAllText(SettingsPath).ShouldBe(text);
        Directory.GetFileSystemEntries(Path.GetDirectoryName(SettingsPath)!).Length.ShouldBe(1);
    }
}
