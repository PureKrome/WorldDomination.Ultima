using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

public sealed class PressKeyTests
{
    [Fact]
    public void PressKey_GivenAnIgnoredExtendedKey_ShouldNotSkipTheIntro()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.FirstIntro);

        // Act.
        session.PressKey(new DosKey(0, 0x47));
        session.Tick();
        var afterIgnored = session.Phase;
        session.PressKey(new DosKey(0, 0x3b));
        session.Tick();

        // Assert.
        afterIgnored.ShouldBe(LauncherPhase.FirstIntro);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Fact]
    public void PressKey_GivenAKeyDuringTheCaptionWait_ShouldBeConsumedAtTheFirstTextPoll()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);

        // Act.
        session.PressKey(DosKey.Enter);
        Advance(session, 4);
        int textDuringWait = session.Text.Count;
        session.Tick();
        int textAtFirstPoll = session.Text.Count;
        Advance(session, 44);
        var phaseAfterWait = session.Phase;
        session.Tick();
        var firstIntroPhase = session.Phase;
        int firstIntroText = session.Text.Count;
        session.Tick();

        // Assert.
        textDuringWait.ShouldBe(0);
        textAtFirstPoll.ShouldBe(1);
        phaseAfterWait.ShouldBe(LauncherPhase.Presents);
        firstIntroPhase.ShouldBe(LauncherPhase.FirstIntro);
        firstIntroText.ShouldBe(3);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }
}
