namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

/// <summary>Issue #302: NO SOUND DEVICE on row 24 for three seconds when the device is seen failing, and the constant line on the settings screen.</summary>
public sealed class SpeakerTests : GameSessionTestsBase
{
    [Fact]
    public void Speaker_GivenItFailedAtStart_ShouldShowNoSoundDeviceForThreeSecondsThenClearIt()
    {
        // Arrange.
        var session = StartedWorld();
        var speaker = new StatusSpeaker { IsWorking = false };
        session.Speaker = speaker;

        // Act and assert.
        session.Advance(Frame);
        session.TextRow(24).TrimEnd().ShouldBe(SpeedRowStart[..25] + "NO SOUND DEVICE");
        session.Advance(TimeSpan.FromSeconds(2));
        session.TextRow(24).ShouldContain("NO SOUND DEVICE");
        session.Advance(TimeSpan.FromSeconds(2));
        session.TextRow(24).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Speaker_GivenItFailedWhileOnTheTitle_ShouldShowTheNoticeOnTheFirstFramePastIt()
    {
        // Arrange: a character is ready, the session is on the title screen and the device never started.
        var bytes = Character(era: 2, map: 0, x: 20, y: 20).ToBytes();
        PlayerRecord.TryRead(bytes, out var record);
        _file.Current = record!;
        AddWorld(GrassTile);
        var session = NewSession();
        session.Speaker = new StatusSpeaker { IsWorking = false };
        ToTitle(session);
        session.Advance(TimeSpan.FromSeconds(5));
        session.TextRow(24).Trim().ShouldBeEmpty();

        // Act.
        Type(session, 'p');

        // Assert.
        session.TextRow(24).ShouldContain("NO SOUND DEVICE");
        session.Advance(TimeSpan.FromSeconds(4));
        session.TextRow(24).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Speaker_GivenItFailsLater_ShouldShowTheNoticeOnceUntilItWorksAgain()
    {
        // Arrange.
        var session = StartedWorld();
        var speaker = new StatusSpeaker();
        session.Speaker = speaker;
        session.Advance(Frame);
        session.TextRow(24).Trim().ShouldBeEmpty();

        // Act.
        speaker.IsWorking = false;
        session.Advance(Frame);
        string shown = session.TextRow(24);
        session.Advance(TimeSpan.FromSeconds(4));
        session.Advance(TimeSpan.FromSeconds(1));
        string later = session.TextRow(24);
        speaker.IsWorking = true;
        session.Advance(Frame);
        speaker.IsWorking = false;
        session.Advance(Frame);

        // Assert.
        shown.ShouldContain("NO SOUND DEVICE");
        later.Trim().ShouldBeEmpty();
        session.TextRow(24).ShouldContain("NO SOUND DEVICE");
    }
}
