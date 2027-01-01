namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandWindowTests;

public sealed class ShowNoticeRowTests : CommandWindowPeriodTestsBase
{
    [Fact]
    public void ShowNoticeRow_GivenFifteenCharacters_ShouldFillColumn25To39AndClearAgain()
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
}
