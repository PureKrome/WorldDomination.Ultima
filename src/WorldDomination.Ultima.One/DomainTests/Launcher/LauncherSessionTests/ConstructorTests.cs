namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

/// <summary>The port's version footer on the title screens (#307): row 24, centred; every other line stays as in DOS.</summary>
public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenAVersion_ShouldAddOnlyTheFooterLine()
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
    public void Constructor_GivenNoVersion_ShouldShowNoFooter()
    {
        // Arrange and act.
        var session = new LauncherSession(VideoAdapter.Ega);

        // Assert.
        session.Text.ShouldAllBe(line => line.Row != 24);
    }
}
