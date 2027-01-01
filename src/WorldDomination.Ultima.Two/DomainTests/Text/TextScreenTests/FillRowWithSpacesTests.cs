namespace WorldDomination.Ultima.Two.DomainTests.Text.TextScreenTests;

public sealed class FillRowWithSpacesTests
{
    [Fact]
    public void FillRowWithSpaces_GivenARow_ShouldBlankThe40ColumnsAndLeaveTheCursorBeyondTheEdge()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(0, 23);
        screen.Print("CAPTION");

        // Act.
        screen.FillRowWithSpaces(23);

        // Assert.
        screen.RowText(23).ShouldBe(new string(' ', TextScreen.Columns));
        screen.CharacterAt(0, 23).ShouldBe((byte)' ');
        screen.Row.ShouldBe(23);
    }
}
