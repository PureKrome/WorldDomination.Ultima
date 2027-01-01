namespace WorldDomination.Ultima.Two.PresentationTests.Sound.RecoveringSpeakerDeviceTests;

public sealed class DisposeTests : RecoveringSpeakerDeviceTestsBase
{
    [Fact]
    public void Dispose_GivenAnOpenStream_ShouldDisposeTheStreamAndLeaveTheDeviceSilent()
    {
        // Arrange.
        var stream = new FakeStream();
        _opens.Enqueue(() => stream);
        var device = Create();

        // Act.
        device.Dispose();

        // Assert.
        stream.Disposed.ShouldBeTrue();
        device.TrySubmit(new short[1]).ShouldBeFalse();
    }
}
