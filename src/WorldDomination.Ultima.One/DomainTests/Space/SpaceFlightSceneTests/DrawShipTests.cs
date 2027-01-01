namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSceneTests;

public sealed class DrawShipTests
{
    [Fact]
    public void DrawShip_GivenEgaOverColorWithAClearReadPlane_ShouldXorAllPlanesWithoutReportingOverlap()
    {
        // Arrange.
        const int x = 140, y = 70;
        var scene = new SpaceFlightScene(SpaceFlightFixture.Assets(VideoAdapter.Ega));
        var frame = new byte[SpaceFlightSession.PixelCount];
        // The star sprite at (138, 67) lights (140, 70) with its second slot (EGA colour 14).
        scene.DrawScenery(new((138, 67), (200, 100)), home: true);

        // Act.
        bool first = scene.DrawShip(0, SpaceHeading.Left, x, y);
        scene.CopyPixels(frame);
        int combined = frame[y * 320 + x];
        bool second = scene.DrawShip(0, SpaceHeading.Left, x, y);
        scene.CopyPixels(frame);

        // Assert.
        first.ShouldBeFalse();
        combined.ShouldBe(1);
        second.ShouldBeTrue();
        frame[y * 320 + x].ShouldBe((byte)14);
    }
}
