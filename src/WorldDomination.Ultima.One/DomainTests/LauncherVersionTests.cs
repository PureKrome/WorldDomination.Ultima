using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The port's version footer on the title screens (#307): row 24, centred; every other line stays as in DOS.</summary>
public sealed class LauncherVersionTests
{
    [Fact]
    public void Loading_WithAVersion_AddsOnlyTheFooterLine()
    {
        // Arrange.
        var plain = new LauncherSession(VideoAdapter.Ega);

        // Act.
        var session = new LauncherSession(VideoAdapter.Ega, null, "0.1.0");

        // Assert.
        session.Text.Take(plain.Text.Count).ShouldBe(plain.Text);
        session.Text.Count.ShouldBe(plain.Text.Count + 1);
        session.Text[^1].ShouldBe(new ScreenText(13, 24, "Version 0.1.0", 15));
    }

    [Fact]
    public void Credits_WithAVersion_AddsTheFooterAndNothingElse()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Cga, null, "0.1.0");
        session.Start(new byte[16_384]);
        for (int i = 0; i < 500 && session.Phase != LauncherPhase.FirstIntro; i++)
        {
            session.Tick();
        }

        session.PressKey(DosKey.Enter);
        session.Tick();
        session.AdvanceCurtain(LauncherCurtain.ClearDuration + LauncherCurtain.RevealDuration);

        // Assert.
        session.Phase.ShouldBe(LauncherPhase.Credits);
        session.Text.Count.ShouldBe(5);
        session.Text[^1].ShouldBe(new ScreenText(13, 24, "Version 0.1.0", 3));
    }

    [Fact]
    public void Loading_WithoutAVersion_ShowsNoFooter()
    {
        // Arrange and act.
        var session = new LauncherSession(VideoAdapter.Ega);

        // Assert.
        session.Text.ShouldAllBe(line => line.Row != 24);
    }
}
