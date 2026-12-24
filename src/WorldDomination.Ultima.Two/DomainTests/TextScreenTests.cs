using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class TextScreenTests
{
    [Fact]
    public void Reset_AfterWriting_ClearsTheScreenAndHomesTheCursor()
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

    [Fact]
    public void Print_WithALeftMargin_ReturnsToItOnCarriageReturnAndWrap()
    {
        // Arrange: a window whose last column is 3.
        var screen = new TextScreen { LeftMargin = 1, Width = 3 };
        screen.SetCursor(1, 0);

        // Act.
        screen.Print("ABCD\rE");
        screen.Reset();
        int afterReset = screen.LeftMargin;
        screen.LeftMargin = 1;
        screen.Width = 3;
        screen.SetCursor(1, 0);
        screen.Print("ABCD\rE");

        // Assert.
        afterReset.ShouldBe(0);
        screen.RowText(0)[..4].ShouldBe(" ABC");
        screen.RowText(1)[..4].ShouldBe(" D  ");
        screen.RowText(2)[..4].ShouldBe(" E  ");
    }

    [Fact]
    public void Print_Text_WritesFromTheCursorWithTheCurrentColour()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(16, 10);
        screen.Attribute = TextScreen.NumberAttribute;

        // Act.
        screen.Print("ORIGIN");

        // Assert.
        screen.RowText(10).Substring(16, 6).ShouldBe("ORIGIN");
        screen.CharacterAt(16, 10).ShouldBe((byte)'O');
        screen.AttributeAt(21, 10).ShouldBe(TextScreen.NumberAttribute);
        screen.AttributeAt(22, 10).ShouldBe((byte)0);
        screen.Column.ShouldBe(22);
    }

    [Fact]
    public void PutChar_CarriageReturn_MovesToTheNextRowAtTheMargin()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(9, 3);

        // Act.
        screen.PutChar(0x0d);

        // Assert.
        screen.Column.ShouldBe(0);
        screen.Row.ShouldBe(4);
    }

    [Fact]
    public void PutChar_LineFeedAlone_MovesDownKeepingTheColumn()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(9, 3);

        // Act.
        screen.PutChar(0x0a);

        // Assert.
        screen.Column.ShouldBe(9);
        screen.Row.ShouldBe(4);
    }

    [Fact]
    public void PutChar_CarriageReturnAndLineFeed_MoveDownTwoRows()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        screen.Print("\r\n");

        // Assert.
        screen.Row.ShouldBe(2);
        screen.Column.ShouldBe(0);
    }

    [Fact]
    public void PutChar_HighBitSet_IsMaskedToSevenBits()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        screen.PutChar(0xc1);

        // Assert.
        screen.CharacterAt(0, 0).ShouldBe((byte)'A');
    }

    [Fact]
    public void PutChar_PastTheLastColumn_WrapsOnlyAfterColumn40()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(38, 5);

        // Act.
        screen.Print("AB");
        int rowAfterTwo = screen.Row;
        int columnAfterTwo = screen.Column;
        screen.Print("C");

        // Assert.
        rowAfterTwo.ShouldBe(5);
        columnAfterTwo.ShouldBe(40);
        screen.CharacterAt(39, 5).ShouldBe((byte)'B');
        screen.Row.ShouldBe(6);
        screen.Column.ShouldBe(0);
    }

    [Fact]
    public void PutChar_TwoCharactersPastTheEdge_WrapsToTheNextRow()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(39, 5);

        // Act.
        screen.Print("XYZ");

        // Assert.
        screen.CharacterAt(39, 5).ShouldBe((byte)'X');
        screen.Row.ShouldBe(6);
        screen.Column.ShouldBe(1);
        screen.CharacterAt(0, 6).ShouldBe((byte)'Z');
    }

    [Fact]
    public void PutChar_LineFeedOnRow23_ScrollsTheWindowOfRows20To23()
    {
        // Arrange.
        var screen = new TextScreen();
        screen.SetCursor(0, 19);
        screen.Print("KEEP");
        screen.SetCursor(0, 20);
        screen.Print("TWENTY");
        screen.SetCursor(0, 23);
        screen.Print("LAST");

        // Act.
        screen.PutChar(0x0a);

        // Assert.
        screen.Row.ShouldBe(23);
        screen.RowText(19).ShouldStartWith("KEEP");
        screen.RowText(20).ShouldBe(new string(' ', TextScreen.Columns));
        screen.RowText(22).ShouldStartWith("LAST");
        screen.RowText(23).ShouldBe(new string(' ', TextScreen.Columns));
    }

    [Fact]
    public void PrintBcd_Byte_WritesTwoDigits()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        screen.PrintBcd(0x90);

        // Assert.
        screen.RowText(0).ShouldStartWith("90 ");
        screen.Column.ShouldBe(2);
    }

    [Fact]
    public void FillRowWithSpaces_Row_BlanksThe40ColumnsAndLeavesTheCursorBeyondTheEdge()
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

    [Fact]
    public void Print_InTheNarrowedWindow_WrapsAfterTheWidthAndScrollsOnlyThoseColumns()
    {
        // Arrange: width 29, as the status panel leaves it, with a status cell to the right.
        var screen = new TextScreen();
        screen.SetCursor(30, 21);
        screen.Print("S");
        screen.Width = 29;
        screen.SetCursor(0, 23);

        // Act: 31 characters wrap after column 29, which scrolls the window.
        screen.Print(new string('x', 31));

        // Assert.
        screen.RowText(22).ShouldBe(new string('x', 30) + new string(' ', 10));
        screen.RowText(23).TrimEnd().ShouldBe("x");
        screen.CharacterAt(30, 21).ShouldBe((byte)'S');
    }

    [Fact]
    public void Print_Null_Throws()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        var error = Record.Exception(() => screen.Print(null!));

        // Assert.
        error.ShouldBeOfType<ArgumentNullException>();
    }
}
