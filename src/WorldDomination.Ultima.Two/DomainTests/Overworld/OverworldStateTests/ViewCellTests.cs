namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class ViewCellTests
{
    [Fact]
    public void ViewCell_GivenAnOutOfRangeIndex_ShouldThrow()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var exception = Record.Exception(() => state.ViewCell(20, 0));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
