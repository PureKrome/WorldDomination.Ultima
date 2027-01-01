namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandWindowTests;

public sealed class ShowPeriodRowTests : CommandWindowPeriodTestsBase
{
    [Fact]
    public void ShowPeriodRow_GivenTheLongestLine_ShouldNeverScrollAndKeepTheCursorWidthAndColour()
    {
        // Arrange: a window in the state the status panel leaves it, with text in the scrolled rows.
        _window.Print("HELLO");
        _screen.Width = CommandWindow.Width;
        _screen.Attribute = 0x02;
        (int column, int row) = (_screen.Column, _screen.Row);
        string before = _screen.RowText(TextScreen.ScrollTopRow) + _screen.RowText(TextScreen.ScrollBottomRow);

        // Act: ten characters, from column 30 to column 39.
        _window.ShowPeriodRow("\u0005AFTERMATH");

        // Assert.
        _screen.RowText(24).ShouldBe(new string(' ', 30) + "\u0005AFTERMATH");
        (_screen.Column, _screen.Row, _screen.Width, _screen.Attribute).ShouldBe((column, row, CommandWindow.Width, (byte)0x02));
        (_screen.RowText(TextScreen.ScrollTopRow) + _screen.RowText(TextScreen.ScrollBottomRow)).ShouldBe(before);
        _screen.AttributeAt(39, 24).ShouldBe(TextScreen.WhiteAttribute);
    }

    [Fact]
    public void ShowPeriodRow_GivenNull_ShouldClearALineAndLeaveAnEmptyRowAlone()
    {
        // Arrange.
        _window.ShowPeriodRow(null);
        _screen.CharacterAt(30, 24).ShouldBe((byte)0);
        _window.ShowPeriodRow("?");

        // Act.
        _window.ShowPeriodRow(null);

        // Assert.
        _screen.RowText(24).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void ShowPeriodRow_GivenATooLongLine_ShouldThrow()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => _window.ShowPeriodRow(new string('X', 11)));
    }
}
