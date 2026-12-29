using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The Z status screen on its key (docs/ultima2/exe/ULTIMAII-commands.md, "Status screen").</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Press_Z_ShowsTheStatusScreen()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes =>
        {
            bytes[0x2d] = 0; // No spell readied.
            bytes.AsSpan(0x40, 0x70).Clear(); // Nothing carried.
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Assert: the screen is 40 columns of text; column 0 is the margin.
        string[] rows = [.. Enumerable.Range(0, TextScreen.Rows).Select(row => session.TextRow(row).TrimEnd())];
        rows[0].ShouldBe(" A");
        rows[1].ShouldStartWith(" A LEVEL 00 ");
        rows[2].ShouldBeEmpty();
        rows[3].ShouldBe("   WEAPON-HANDS              TORCHES-00");
        rows[4].ShouldBe("   ARMOUR-SKIN                  KEYS-00");
        rows[5].ShouldBe("    SPELL-NONE                 TOOLS-00");
        rows[9].ShouldBe(" WEAPONS:");
        rows[12].ShouldBe(" ARMOUR:");
        rows[14].ShouldBe(" SPELLS:");
        rows[18].ShouldBe(" ITEMS:");
    }

    [Fact]
    public void Press_Z_AListPastTheWindow_WrapsToTheMargin()
    {
        // Arrange: every item, one of each.
        var session = StartedWorld(edit: bytes => bytes.AsSpan(0xa0, 16).Fill(0x01));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Assert: columns 1 to 38, then on from column 1.
        session.TextRow(18).ShouldBe(" ITEMS: RINGS-01 WANDS-01 STAFFS-01 BOO ");
        session.TextRow(19).ShouldStartWith(" TS-01 CLOAKS-01 ");
    }

    [Fact]
    public void Press_AKeyOnTheStatusScreen_ReturnsToTheMapWithAnEmptyCommandWindow()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Character('P'));
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert: the mode change cleared the earlier lines.
        Window(session).ShouldBe(["", "", "", "CMD:"]);
        session.TextRow(TextScreen.ScrollTopRow)[30..].ShouldStartWith("H.P.=");
    }
}
