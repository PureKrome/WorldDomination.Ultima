using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>Tests that GEN screen text is ported from the executable data segment (decision U1-16).</summary>
public sealed class GenTextTests
{
    /// <summary>Verifies GEN 1000:06bb menu text uses the ported DOS strings.</summary>
    [Fact]
    public void Lines_MainMenu_UsesPortedDosStrings()
    {
        var text = new GenText(VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);

        var lines = text.Lines(session).ToArray();

        lines[0].ShouldBe(new ScreenText(12, 6, "*** Ultima I ***", 15));
        lines[4].ShouldBe(new ScreenText(8, 14, "a) Generate new character", 11));
        lines[6].Value.ShouldBe("Thy choice: _");
    }

    /// <summary>Verifies GEN 1000:07e2 and 0a91 print race and class names from the DS pointer tables.</summary>
    [Fact]
    public void Lines_Creation_ReadsRaceAndClassNamesFromPointerTables()
    {
        var text = new GenText(VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('A');
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(' ');
        session.PressKey('b');
        session.PressKey('a');
        session.PressKey('d');

        var values = text.Lines(session).Select(line => line.Value).ToArray();

        values.ShouldContain("Race: Elf");
        values.ShouldContain("Class: Thief");
    }

    /// <summary>Verifies GEN 0d18/0e07: heading at column 9, caps around it, row caps, and dac accent colour.</summary>
    [Fact]
    public void Lines_Creation_UsesHeadingColumnNineCapsAndAccentColour()
    {
        var text = new GenText(VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('A');
        session.PressKey(Down);

        var lines = text.Lines(session).ToArray();
        var caps = text.Caps(session).ToArray();

        lines[0].ShouldBe(new ScreenText(9, 0, " Character Generation ", 15));
        lines.Skip(1).ShouldAllBe(line => line.Color == 11);
        caps.ShouldBe([new(8, 0, true), new(31, 0, false), new(11, 7, true), new(30, 7, false)]);
    }

    /// <summary>Verifies GEN 14bb and 16dc cap columns.</summary>
    [Fact]
    public void Caps_SelectionAndReplacement_UseDosColumns()
    {
        var text = new GenText(VideoAdapter.Ega);
        var selection = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        selection.PressKey('B');

        text.Caps(selection).ShouldBe([new(9, 0, true), new(31, 0, false)]);
    }

    /// <summary>Verifies GEN 1000:136f error text uses the DOS position and the daa error colour.</summary>
    [Theory]
    [InlineData(VideoAdapter.Ega, 12)]
    [InlineData(VideoAdapter.Cga, 1)]
    public void Lines_SaveError_UsesDosPositionAndErrorColour(VideoAdapter adapter, int colour)
    {
        var text = new GenText(adapter);
        var session = new GenSession(new(adapter, null), _ => default);
        session.PressKey('A');
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        foreach (char key in " aaaZ\rY")
        {
            session.PressKey(key);
        }

        // No storage is attached, so the save fails and GEN shows the error screen.
        session.Screen.ShouldBe(GenScreen.SaveError);
        var rows = text.Lines(session).Take(2).ToArray();

        rows.ShouldBe([new ScreenText(7, 18, "Error writing out character", (byte)colour), new ScreenText(14, 19, "Press RETURN", (byte)colour)]);
    }

    private const char Right = GenCreation.Right;
    private const char Down = GenCreation.Down;
}
