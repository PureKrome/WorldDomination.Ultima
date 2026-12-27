using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The port's version line on the F1 settings screen (#307): row 1, under the title, and nothing else moves.</summary>
public sealed class SettingsScreenVersionTests
{
    [Fact]
    public void Screen_ShowsTheVersionUnderTheTitle()
    {
        // Arrange and act.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null);

        // Assert.
        screen.Screen.RowText(0).ShouldContain("ULTIMA II SETTINGS");
        screen.Screen.RowText(1).TrimEnd().ShouldBe(new string(' ', 9) + "VERSION " + ProductVersion.Current);
        screen.Screen.RowText(2).ShouldStartWith("SELECT NON-CRASHING BUGS");
    }

    [Fact]
    public void Screen_OnALaterPage_StillShowsTheVersion()
    {
        // Arrange.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null);

        // Act.
        screen.Press(BiosKeys.PageDown);

        // Assert.
        screen.Screen.RowText(1).ShouldContain("VERSION " + ProductVersion.Current);
    }
}
