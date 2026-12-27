using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>Issue #302: NO SOUND DEVICE on row 24 for three seconds when the device is seen failing, and the constant line on the settings screen.</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Speaker_FailedAtStart_ShowsNoSoundDeviceForThreeSecondsThenClearsIt()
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
    public void Speaker_FailedWhileOnTheTitle_ShowsTheNoticeOnTheFirstFramePastIt()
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
    public void Speaker_FailingLater_ShowsTheNoticeOnceUntilItWorksAgain()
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

    [Theory]
    [InlineData(true, "AUDIO: OK")]
    [InlineData(false, "AUDIO: FAILED (SEE AUDIO.LOG)")]
    public void Settings_ShowTheAudioStateOnRowFive(bool working, string expected)
    {
        // Arrange.
        var screen = new SettingsScreen(OriginalBugs.Faithful, _ => null) { AudioWorking = working };

        // Assert.
        screen.Screen.RowText(5).TrimEnd().ShouldBe(expected);
    }

    private sealed class StatusSpeaker : ISpeakerOutput
    {
        public bool IsWorking { get; set; } = true;

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
        }
    }
}
