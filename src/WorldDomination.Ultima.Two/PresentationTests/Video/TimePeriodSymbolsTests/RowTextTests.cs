namespace WorldDomination.Ultima.Two.PresentationTests.Video.TimePeriodSymbolsTests;

public sealed class RowTextTests
{
    [Fact]
    public void RowText_GivenKnownAndUnknown_ShouldShowSymbolAndNameOrAQuestionMark()
    {
        TimePeriodSymbols.RowText(4, known: true).ShouldBe("\u0005AFTERMATH");
        TimePeriodSymbols.RowText(4, known: false).ShouldBe("?");
        TimePeriodSymbols.Names.Max(name => name.Length).ShouldBeLessThanOrEqualTo(TextScreen.Columns - 31);
    }
}
