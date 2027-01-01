namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

/// <summary>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</summary>
public sealed class FlashPaletteTests
{
    [Fact]
    public void FlashPalette_GivenTheRegistersAtDs0c5e_ShouldDecodeThePalette()
    {
        // Arrange and act. The registers start 3f 3e ... 38, 07 ... 00; the intensity bits are bits 3-5.
        var ega = MondainArena.FlashPalette(VideoAdapter.Ega);

        // Assert.
        ega[0].ShouldBe(0xFFFFFF);
        ega[1].ShouldBe(0xFFFF55);
        ega[7].ShouldBe(0x555555);
        ega[8].ShouldBe(0xAAAAAA);
        ega[15].ShouldBe(0x000000);
        MondainArena.FlashPalette(VideoAdapter.Cga).ShouldBe([0xFFFFFF, 0x00AA00, 0xAA0000, 0xAA5500]);
    }
}
