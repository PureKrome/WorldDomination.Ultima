namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainTilesTests;

public sealed class ReadTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 64, 3)]
    [InlineData(VideoAdapter.Ega, 128, 15)]
    [InlineData(VideoAdapter.Tandy, 128, 15)]
    public void Read_GivenATileOverlay_ShouldPreserveDosLoadOrder(
        VideoAdapter adapter,
        int stride,
        int prefixPixel)
    {
        // Arrange. Mondain tile 0 is lit and the rest are blank; every map tile is lit.
        var mond = new byte[19 * stride];
        mond.AsSpan(0, stride).Fill(0xff);
        var tiles = new byte[52 * stride];
        tiles.AsSpan().Fill(0xff);

        // Act.
        var bank = MondainTiles.Read(
            adapter,
            mond,
            tiles).ShouldNotBeNull();

        // Assert. Map tiles 0-10 land in slots 10-20, then the 19 Mondain tiles cover slots 1-19.
        bank.Pixel(0, 0, 0).ShouldBe((byte)0);
        bank.Pixel(1, 0, 0).ShouldBe((byte)prefixPixel);
        bank.Pixel(10, 0, 0).ShouldBe((byte)0);
        bank.Pixel(19, 15, 15).ShouldBe((byte)0);
        bank.Pixel(20, 0, 0).ShouldBe((byte)prefixPixel);
        Should.Throw<ArgumentOutOfRangeException>(() => bank.Pixel(0xa80 / stride, 0, 0));

        MondainTiles.Read(adapter, mond.AsSpan(0, 19 * stride - 1), tiles).ShouldBeNull();
        MondainTiles.Read(adapter, mond, tiles.AsSpan(0, 11 * stride - 1)).ShouldBeNull();
    }
}
