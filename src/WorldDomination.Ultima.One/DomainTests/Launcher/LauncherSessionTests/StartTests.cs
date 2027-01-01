using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

public sealed class StartTests
{
    [Fact]
    public void Start_GivenACastleThatCannotBeDecoded_ShouldRemainLoading()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega, "C");
        int loadingText = session.Text.Count;
        byte loadingPixel = Pixel(session, 112, 58);

        // Act.
        var ex = Should.Throw<InvalidDataException>(() => session.Start(new byte[16_191]));
        var phaseAfterFailure = session.Phase;
        session.Start(new byte[16_192]);

        // Assert.
        loadingText.ShouldBe(3);
        loadingPixel.ShouldBe((byte)2);
        ex.Message.ShouldContain("CASTLE.4");
        phaseAfterFailure.ShouldBe(LauncherPhase.Loading);
        session.Phase.ShouldBe(LauncherPhase.Fizzle);
        session.Text.ShouldBeEmpty();
    }
}
