namespace WorldDomination.Ultima.Two.DomainTests.Text.TextScreenTests;

public sealed class PutCharTests
{
    [Fact]
    public void PutChar_GivenACarriageReturn_ShouldMoveToTheNextRowAtTheMargin()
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
    public void PutChar_GivenALineFeedAlone_ShouldMoveDownKeepingTheColumn()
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
    public void PutChar_GivenACarriageReturnAndLineFeed_ShouldMoveDownTwoRows()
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
    public void PutChar_GivenTheHighBitSet_ShouldMaskItToSevenBits()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        screen.PutChar(0xc1);

        // Assert.
        screen.CharacterAt(0, 0).ShouldBe((byte)'A');
    }

    [Fact]
    public void PutChar_GivenACharacterPastTheLastColumn_ShouldWrapOnlyAfterColumn40()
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
    public void PutChar_GivenTwoCharactersPastTheEdge_ShouldWrapToTheNextRow()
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
    public void PutChar_GivenALineFeedOnRow23_ShouldScrollTheWindowOfRows20To23()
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
}
