namespace WorldDomination.Ultima.Two.DomainTests.Launcher.FileSettingsStoreTests;

public sealed class ReadTests
{
    [Fact]
    public void Read_GivenAMissingAndAPresentFile_ShouldReadNullOrText()
    {
        // Arrange.
        using var folder = new TempFolder();
        string path = folder.Combine("settings.json");
        var store = new FileSettingsStore();

        // Act.
        string? missing = store.Read(path);
        File.WriteAllText(path, "{}");
        string? present = store.Read(path);

        // Assert.
        missing.ShouldBeNull();
        present.ShouldBe("{}");
    }
}
