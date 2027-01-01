namespace WorldDomination.Ultima.Two.PresentationTests.Sound.RecoveringSpeakerDeviceTests;

public sealed class SoundQueuedTests : RecoveringSpeakerDeviceTestsBase
{
    [Fact]
    public void SoundQueued_GivenTheIntervalHasPassed_ShouldOpenTheStreamAgainAndNotLogASameFailureTwice()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();

        // Act.
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool whileDown = device.TrySubmit(new short[4]);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool afterRecovery = device.TrySubmit(new short[4]);

        // Assert.
        whileDown.ShouldBeFalse();
        afterRecovery.ShouldBeTrue();
        _opened.ShouldBe(3);
        _lines.Count.ShouldBe(1);
    }

    [Fact]
    public void SoundQueued_GivenTheIntervalHasNotPassed_ShouldNotOpenAgain()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        using var device = Create();

        // Act.
        _time.Advance(RecoveringSpeakerDevice.RetryInterval - TimeSpan.FromMilliseconds(1));
        device.SoundQueued();

        // Assert.
        _opened.ShouldBe(1);
    }

    [Fact]
    public void SoundQueued_GivenAFailedDeviceAndAPlayerPlayingAfterTheInterval_ShouldOpenItAgain()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();
        var player = new SpeakerSoundPlayer(device);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);

        // Act.
        player.Play(SpeakerRoutines.Play(SpeakerSound.Beep, new SpeakerConditions(false, 0)));
        player.Feed();

        // Assert.
        _opened.ShouldBe(2);
        device.PendingChunks.ShouldBe(SpeakerSoundPlayer.TargetChunks);
    }
}
