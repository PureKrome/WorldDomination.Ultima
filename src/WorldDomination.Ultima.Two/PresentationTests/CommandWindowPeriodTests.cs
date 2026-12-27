using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class CommandWindowPeriodTests
{
    private readonly TextScreen _screen = new();
    private readonly CommandWindow _window;

    public CommandWindowPeriodTests() => _window = new CommandWindow(_screen);

    [Fact]
    public void ShowPeriodRow_LongestLine_NeverScrollsAndKeepsTheCursorWidthAndColour()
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
    public void ShowNoticeRow_FifteenCharacters_FillsColumn25To39AndClearsAgain()
    {
        // Act.
        _window.ShowNoticeRow("NO SOUND DEVICE");
        string shown = _screen.RowText(24);
        _window.ShowNoticeRow(null);

        // Assert.
        shown.ShouldBe(new string(' ', 25) + "NO SOUND DEVICE");
        _screen.RowText(24).Trim().ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => _window.ShowNoticeRow(new string('X', 16)));
    }

    [Fact]
    public void ShowPeriodRow_Null_ClearsALineAndLeavesAnEmptyRowAlone()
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
    public void ShowPeriodRow_TooLong_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => _window.ShowPeriodRow(new string('X', 11)));
    }
}
