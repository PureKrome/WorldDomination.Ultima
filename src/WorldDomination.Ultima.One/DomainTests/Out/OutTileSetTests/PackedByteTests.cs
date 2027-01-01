namespace WorldDomination.Ultima.One.DomainTests.Out.OutTileSetTests;

public sealed class PackedByteTests
{
    [Fact]
    public void PackedByte_GivenTheFirstTileRows_ShouldShiftWithTheWaterPhase()
    {
        // Arrange. EGA rows are 8 bytes; tile zero rows rotate and later tiles do not.
        var bytes = new byte[OutTileSet.FileSize(VideoAdapter.Ega)];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(i % 251);
        }

        var tiles = new OutTileSet(VideoAdapter.Ega, bytes);
        const int tileZeroBytes = OutTileSet.Size * 8;

        // Act.
        byte rotated = tiles.PackedByte(8 + 3, waterPhase: 1);
        byte unshifted = tiles.PackedByte(8 + 3, waterPhase: 0);
        byte laterTile = tiles.PackedByte(tileZeroBytes + 5, waterPhase: 7);

        // Assert.
        rotated.ShouldBe(bytes[3]);
        unshifted.ShouldBe(bytes[11]);
        laterTile.ShouldBe(bytes[tileZeroBytes + 5]);
    }
}
