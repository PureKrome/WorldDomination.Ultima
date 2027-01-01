namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootScriptTests;

/// <summary>The port's version footer on the title screen (#307): only row 24 differs from the DOS screen.</summary>
public sealed class VersionFooterTests
{
    [Fact]
    public void VersionFooter_GivenALongVersion_ShouldStayOnTheScreen()
    {
        // Arrange and act.
        var line = BootScript.VersionFooter(new string('9', 60));

        // Assert.
        line.Column.ShouldBe(0);
        line.Row.ShouldBe(24);
    }
}
