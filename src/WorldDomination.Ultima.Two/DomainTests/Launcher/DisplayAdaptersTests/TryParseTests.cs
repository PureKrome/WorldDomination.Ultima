namespace WorldDomination.Ultima.Two.DomainTests.Launcher.DisplayAdaptersTests;

public sealed class TryParseTests
{
    [Fact]
    public void TryParse_GivenNamesAndParsing_ShouldBeCgaOnly()
    {
        // Arrange and act.
        bool cga = DisplayAdapters.TryParse(" Cga ", out var adapter);
        bool ega = DisplayAdapters.TryParse("ega", out _);
        bool blank = DisplayAdapters.TryParse(null, out _);

        // Assert.
        cga.ShouldBeTrue();
        adapter.ShouldBe(DisplayAdapter.Cga);
        ega.ShouldBeFalse();
        blank.ShouldBeFalse();
        DisplayAdapters.NameOf(DisplayAdapter.Cga).ShouldBe("cga");
        DisplayAdapters.Supported.ShouldBe([DisplayAdapter.Cga]);
        Should.Throw<ArgumentOutOfRangeException>(() => DisplayAdapters.NameOf((DisplayAdapter)99));
    }
}
