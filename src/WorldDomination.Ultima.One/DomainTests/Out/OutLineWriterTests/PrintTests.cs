namespace WorldDomination.Ultima.One.DomainTests.Out.OutLineWriterTests;

/// <summary>OUT names, articles and coin lines (0761, b900, 3c31, 873d). Synthetic data only.</summary>
public sealed class PrintTests
{
    [Fact]
    public void Print_GivenTheCursorWasReset_ShouldOverwriteTheOpenRowAndKeepItsTail()
    {
        // Arrange. a043 draws characters at the cursor without clearing the rest of row 24.
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print("Killed the QA imp");
        writer.ResetCursor();

        // Act.
        writer.Line("Wolf");

        // Assert.
        lines.ShouldBe(["Wolfed the QA imp"]);
        writer.Open.ShouldBe(new OutOpenRow("", 0));
    }
}
