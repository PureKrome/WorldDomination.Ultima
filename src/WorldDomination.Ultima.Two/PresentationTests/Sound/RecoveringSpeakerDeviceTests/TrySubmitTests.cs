namespace WorldDomination.Ultima.Two.PresentationTests.Sound.RecoveringSpeakerDeviceTests;

public sealed class TrySubmitTests : RecoveringSpeakerDeviceTestsBase
{
    [Fact]
    public void TrySubmit_GivenAFailureToStart_ShouldBeFalseAndLogTheTypeAndMessageOnce()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        using var device = Create();
        short[] chunk = new short[4];

        // Act.
        bool submitted = device.TrySubmit(chunk);
        device.SoundQueued();
        device.SoundQueued();

        // Assert. Within the interval there is no second attempt and no second line.
        submitted.ShouldBeFalse();
        device.PendingChunks.ShouldBe(0);
        _opened.ShouldBe(1);
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("System.InvalidOperationException: no device");
        _lines[0].ShouldContain("start");
    }

    [Fact]
    public void TrySubmit_GivenTheStreamFailsLater_ShouldLogItDisposeTheStreamAndRecoverLater()
    {
        // Arrange.
        var broken = new FakeStream { FailSubmit = true };
        _opens.Enqueue(() => broken);
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();

        // Act.
        bool first = device.TrySubmit(new short[4]);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool second = device.TrySubmit(new short[4]);

        // Assert.
        first.ShouldBeFalse();
        second.ShouldBeTrue();
        broken.Disposed.ShouldBeTrue();
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("submit");
        _lines[0].ShouldContain("System.NotSupportedException: lost");
    }

    [Fact]
    public void TrySubmit_GivenAWorkingStream_ShouldSubmitAndReportPending()
    {
        // Arrange.
        var stream = new FakeStream();
        _opens.Enqueue(() => stream);
        using var device = Create();

        // Act.
        bool submitted = device.TrySubmit(new short[] { 1, 2 });

        // Assert.
        submitted.ShouldBeTrue();
        device.PendingChunks.ShouldBe(1);
        stream.Submitted.ShouldBe([1, 2]);
        _lines.ShouldBeEmpty();
    }
}
