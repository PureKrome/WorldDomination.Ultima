namespace WorldDomination.Ultima.One.DomainTests.Out.OutTileSetTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenTheWrongLength_ShouldThrow()
    {
        // Arrange.
        var bytes = new byte[10];

        // Act.
        var act = () => new OutTileSet(VideoAdapter.Ega, bytes);

        // Assert.
        Should.Throw<InvalidDataException>(act);
    }
}
