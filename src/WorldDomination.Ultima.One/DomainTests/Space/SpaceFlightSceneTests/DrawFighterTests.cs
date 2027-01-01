namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSceneTests;

public sealed class DrawFighterTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 3)]
    [InlineData(VideoAdapter.Ega, 15)]
    [InlineData(VideoAdapter.Tandy, 15)]
    public void DrawFighter_GivenANonzeroPhaseAndFrame_ShouldOrDrawThenClearTheMask(VideoAdapter adapter, int white)
    {
        var scene = new SpaceFlightScene(SpaceFlightFixture.Assets(adapter));
        var pixels = new byte[SpaceFlightSession.PixelCount];
        scene.DrawFrontFrame();
        const int x = 103, y = 50, frame = 6;
        scene.DrawStar(x + frame + 1, y, visible: true);
        scene.DrawFighter(x, y, frame, visible: true);
        scene.DrawFighter(x, y, frame, visible: true);
        scene.CopyPixels(pixels);
        pixels[y * 320 + x + frame].ShouldBe((byte)white);
        pixels[y * 320 + x].ShouldBe((byte)0);
        scene.DrawFighter(x, y, frame, visible: false);
        scene.CopyPixels(pixels);
        pixels[y * 320 + x + frame].ShouldBe((byte)0);
        pixels[y * 320 + x + frame + 1].ShouldBe((byte)white);
    }
}
