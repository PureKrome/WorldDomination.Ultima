using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceSectorTravelFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class PollScanTests
{
    [Fact]
    public void PollScan_GivenTheCurrentSector_ShouldBlinkAndNotSteerOnAcknowledgement()
    {
        // Arrange.
        var visit = Start(321);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        const int marker = 76 * 320 + 165;
        SpaceFlightSessionFixture.Poll(visit, (byte)'I');

        // Act.
        visit.CopyPixels(pixels);
        byte on = pixels[marker];
        visit.BeginPoll(UnexpectedKey).ShouldBeFalse();
        visit.PollScan(() => 0, blinkElapsed: true);
        visit.CopyPixels(pixels);
        byte off = pixels[marker];
        visit.PollScan(() => 0, blinkElapsed: true);
        visit.CopyPixels(pixels);
        byte restored = pixels[marker];
        visit.PollScan(() => 3, blinkElapsed: false);

        // Assert.
        on.ShouldBe((byte)3);
        off.ShouldBe((byte)0);
        restored.ShouldBe(on);
        visit.ShowingScan.ShouldBeFalse();
        visit.IsFrontView.ShouldBeFalse();
        visit.Fuel.ShouldBe((short)321);
    }
}
