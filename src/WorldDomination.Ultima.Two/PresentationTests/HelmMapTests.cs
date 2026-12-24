using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The V map, with the expected pixels taken by hand from <c>29d2-2b8e</c> (docs/exe/ULTIMAII-commands.md, "The helm's map").</summary>
public sealed class HelmMapTests
{
    private const string Dense = "0,0 1,0 2,0 3,0 0,1 1,1 2,1 3,1";
    private const string Other = "1,0 2,0 1,1 2,1";

    [Theory]
    [InlineData(0x00, "")]
    [InlineData(0x04, "1,0 3,0")]
    [InlineData(0x08, "1,0 3,1")]
    [InlineData(0x0c, "1,0 3,0 1,1 3,1")]
    [InlineData(0x10, Dense)]
    [InlineData(0x70, "0,0 2,0 0,1 2,1")]
    [InlineData(0x01, Other)]
    [InlineData(0x77, Other)]
    [InlineData(0x78, Dense)]
    [InlineData(0xef, Dense)]
    [InlineData(0xf0, Other)]
    public void Draw_OneCell_PlotsThePixelsOfItsByte(int tile, string expected)
    {
        // Arrange: cell (2, 3) has its top left at (16 + 8, 16 + 12).
        var map = WorldMap.Empty;
        map.SetTile(2, 3, (byte)tile);
        var video = new CgaVideo();

        // Act.
        HelmMap.Draw(video, map);

        // Assert: nothing else on the whole screen is lit.
        var lit = from y in Enumerable.Range(0, CgaVideo.Height)
                  from x in Enumerable.Range(0, CgaVideo.Width)
                  where video.PixelAt(x, y) != 0
                  select $"{x - 24},{y - 28}";
        string.Join(' ', lit).ShouldBe(expected);
    }

    [Fact]
    public void Draw_AFullMap_StopsAfterMapRow35()
    {
        // Arrange.
        var map = WorldMap.Empty;
        for (int y = 0; y < WorldMap.Side; y++)
        {
            for (int x = 0; x < WorldMap.Side; x++)
            {
                map.SetTile((byte)x, (byte)y, 0x10);
            }
        }

        var video = new CgaVideo();

        // Act.
        HelmMap.Draw(video, map);

        // Assert: map row 35 is screen rows 156 to 159, plotted in its first two; the last column ends at x 271; nothing from screen row 160 down.
        video.PixelAt(16, 156).ShouldBe(3);
        video.PixelAt(271, 157).ShouldBe(3);
        video.PixelAt(272, 157).ShouldBe(0);
        video.PixelAt(16, 158).ShouldBe(0);
        Enumerable.Range(160, CgaVideo.Height - 160)
            .SelectMany(y => Enumerable.Range(0, CgaVideo.Width).Select(x => video.PixelAt(x, y)))
            .ShouldAllBe(colour => colour == 0);
    }
}
