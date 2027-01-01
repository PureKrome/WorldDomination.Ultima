namespace WorldDomination.Ultima.One.DomainTests.Space.SpacePackedBlitterTests;

public sealed class DrawTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 4, 8, 3)]
    [InlineData(VideoAdapter.Tandy, 2, 16, 1)]
    public void Draw_GivenColoredOverlapAndClippedRows_ShouldUseTheAlignedSpriteAndXor(
        VideoAdapter adapter,
        int pixelsPerByte,
        int rowBytes,
        int phase)
    {
        // Arrange.
        const int shipType = 2, orientation = 3, xByte = 15, y = 17;
        var bank = new byte[7296];
        int start = (4 * shipType + orientation) * 0x260 + phase * rowBytes * 19;
        bank[start] = 0xff;
        bank[start + rowBytes] = 0x08;
        bank[start + rowBytes + 1] = 0x04;
        int stride = 320 / pixelsPerByte;
        var surface = new byte[stride * 200];
        int visible = (y + 1) * stride + xByte;
        surface[visible] = 0x0c;
        surface[visible + 1] = 0x08;
        var position = (xByte * pixelsPerByte + phase, y);

        // Act.
        bool overlap = SpacePackedBlitter.Draw(
            adapter,
            bank,
            surface,
            shipType,
            SpaceHeading.Down,
            position);
        byte first = surface[visible];
        byte second = surface[visible + 1];
        _ = SpacePackedBlitter.Draw(
            adapter,
            bank,
            surface,
            shipType,
            SpaceHeading.Down,
            position);

        // Assert.
        overlap.ShouldBeTrue();
        surface[y * stride + xByte].ShouldBe((byte)0);
        first.ShouldBe((byte)0x04);
        second.ShouldBe((byte)0x0c);
        surface[visible].ShouldBe((byte)0x0c);
        surface[visible + 1].ShouldBe((byte)0x08);
    }
}
