namespace WorldDomination.Ultima.Two.DomainTests.Text.TextScreenTests;

public sealed class PrintTests
{
    [Fact]
    public void Print_GivenALeftMargin_ShouldReturnToItOnCarriageReturnAndWrap()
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
    public void Print_GivenText_ShouldWriteFromTheCursorWithTheCurrentColour()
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
    public void Print_GivenTheNarrowedWindow_ShouldWrapAfterTheWidthAndScrollOnlyThoseColumns()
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
    public void Print_GivenNull_ShouldThrow()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        var error = Record.Exception(() => screen.Print(null!));

        // Assert.
        error.ShouldBeOfType<ArgumentNullException>();
    }
}
