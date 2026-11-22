using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutTileSetTests
{
    [Fact]
    public void FileName_UnknownAdapter_Throws()
    {
        // Arrange.
        // Act.
        var act = () => { _ = OutTileSet.FileName((VideoAdapter)99); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Constructor_WrongLength_Throws()
    {
        // Arrange.
        var bytes = new byte[10];

        // Act.
        var act = () => new OutTileSet(VideoAdapter.Ega, bytes);

        // Assert.
        Should.Throw<InvalidDataException>(act);
    }

    [Fact]
    public void PackedByte_FirstTileRows_ShiftWithWaterPhase()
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
