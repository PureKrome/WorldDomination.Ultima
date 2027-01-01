using WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.FileSettingsStoreTests;

public sealed class WriteTests : GameSettingsBugsTestsBase
{
    [Fact]
    public void Write_GivenAMissingFolder_ShouldCreateTheFolderAndReplaceTheFile()
    {
        // Arrange.
        string path = Path.Combine(_folder, "nested", "settings.json");
        var store = new FileSettingsStore();

        // Act.
        store.Write(path, "{\"video\":\"cga\"}");
        store.Write(path, "{\"video\":\"cga\",\"fixRaceShift\":true}");

        // Assert.
        store.Read(path).ShouldBe("{\"video\":\"cga\",\"fixRaceShift\":true}");
        File.Exists(path + ".tmp").ShouldBeFalse();
    }
}
