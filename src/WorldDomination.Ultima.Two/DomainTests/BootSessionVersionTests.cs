using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

/// <summary>The port's version footer on the title screen (#307): only row 24 differs from the DOS screen.</summary>
public sealed class BootSessionVersionTests
{
    private static BootSession ToTitle(string? version)
    {
        var session = new BootSession(new BlankFile(), new GameSpeed(), null, version);
        session.Step(BootSession.Escape);
        return session;
    }

    [Fact]
    public void Title_WithAVersion_DiffersFromDosOnlyOnRow24()
    {
        // Arrange and act.
        var plain = ToTitle(null);
        var versioned = ToTitle("0.1.0");

        // Assert.
        versioned.Phase.ShouldBe(BootPhase.Title);
        for (int row = 0; row < 24; row++)
        {
            versioned.Screen.RowText(row).ShouldBe(plain.Screen.RowText(row));
        }

        plain.Screen.RowText(24).Trim().ShouldBeEmpty();
        versioned.Screen.RowText(24).ShouldBe(new string(' ', 13) + "VERSION 0.1.0" + new string(' ', 14));
        (versioned.Screen.Column, versioned.Screen.Row).ShouldBe((plain.Screen.Column, plain.Screen.Row));
    }

    [Fact]
    public void VersionFooter_ALongVersion_StaysOnTheScreen()
    {
        // Arrange and act.
        var line = BootScript.VersionFooter(new string('9', 60));

        // Assert.
        line.Column.ShouldBe(0);
        line.Row.ShouldBe(24);
    }

    private sealed class BlankFile : IPlayerFile
    {
        public PlayerRecord? Read() => PlayerRecord.Empty;

        public void Write(PlayerRecord record)
        {
        }
    }
}
