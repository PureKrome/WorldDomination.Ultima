namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.GameFolderTests;

public sealed class SourceTextTests
{
    [Theory]
    [InlineData(FolderSource.Chosen, "chosen in Settings")]
    [InlineData(FolderSource.Steam, "found in Steam")]
    [InlineData(FolderSource.Gog, "found in GOG")]
    public void SourceText_GivenEachSource_ShouldReturnPlayerWording(FolderSource source, string expected)
    {
        // Arrange.
        var folder = new GameFolder("G", source);

        // Act.
        string text = folder.SourceText;

        // Assert.
        text.ShouldBe(expected);
    }
}
