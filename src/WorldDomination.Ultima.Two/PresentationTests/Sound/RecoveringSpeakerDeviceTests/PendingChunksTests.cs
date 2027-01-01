namespace WorldDomination.Ultima.Two.PresentationTests.Sound.RecoveringSpeakerDeviceTests;

public sealed class PendingChunksTests : RecoveringSpeakerDeviceTestsBase
{
    [Fact]
    public void PendingChunks_GivenTheStreamFails_ShouldLogAndBeZero()
    {
        // Arrange.
        _opens.Enqueue(() => new FakeStream { FailPending = true });
        using var device = Create();

        // Act.
        int pending = device.PendingChunks;

        // Assert.
        pending.ShouldBe(0);
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("read");
    }
}
