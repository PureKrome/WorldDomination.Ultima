namespace WorldDomination.Ultima.Two.DomainTests.Text.TextScreenTests;

public sealed class ResetTests
{
    [Fact]
    public void Reset_GivenWrittenText_ShouldClearTheScreenAndHomeTheCursor()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(5, 7);
        screen.Attribute = TextScreen.NumberAttribute;
        screen.Print("HELLO");

        // Act.
        screen.Reset();

        // Assert.
        screen.RowText(7).ShouldBe(new string(' ', TextScreen.Columns));
        screen.Column.ShouldBe(0);
        screen.Row.ShouldBe(0);
        screen.Attribute.ShouldBe(TextScreen.WhiteAttribute);
    }
}
