namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.GogLocatorTests;

public sealed class FindTests
{
    [Fact]
    public void Find_GivenGogGames_ShouldReturnTheFirstExistingUltimaOneFolder()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string ultima = temp.Combine("u1");
        string other = temp.Combine("u4");
        Directory.CreateDirectory(ultima);
        Directory.CreateDirectory(other);
        GogGame[] games =
        [
            new("Ultima IV", other),
            new("Ultima I", temp.Combine("gone")),
            new("Ultima I", null),
            new("Ultima 1", ultima)
        ];

        // Act.
        string? found = GogLocator.Find(games);

        // Assert.
        found.ShouldBe(ultima);
    }
}
