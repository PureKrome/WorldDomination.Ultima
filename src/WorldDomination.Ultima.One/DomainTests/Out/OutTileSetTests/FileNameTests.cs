namespace WorldDomination.Ultima.One.DomainTests.Out.OutTileSetTests;

public sealed class FileNameTests
{
    [Fact]
    public void FileName_GivenAnUnknownAdapter_ShouldThrow()
    {
        // Arrange.
        // Act.
        var act = () => { _ = OutTileSet.FileName((VideoAdapter)99); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
