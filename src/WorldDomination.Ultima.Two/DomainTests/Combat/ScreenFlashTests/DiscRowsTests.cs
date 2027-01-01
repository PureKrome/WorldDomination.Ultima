namespace WorldDomination.Ultima.Two.DomainTests.Combat.ScreenFlashTests;

public sealed class DiscRowsTests
{
    [Fact]
    public void DiscRows_GivenTheBitmap_ShouldMatchTheOneAt5288()
    {
        // Assert: 16 rows of 4 bytes, mirrored top to bottom and left to right, 0xff in the middle of the widest rows.
        var rows = ScreenFlash.DiscRows;
        rows.Length.ShouldBe(64);
        rows[..4].ToArray().ShouldBe(new byte[] { 0x00, 0x0f, 0xf0, 0x00 });
        rows[20..24].ToArray().ShouldBe(new byte[] { 0x3f, 0xff, 0xff, 0xfc });
        for (int row = 0; row < 8; row++)
        {
            rows.Slice(row * 4, 4).ToArray().ShouldBe(rows.Slice((15 - row) * 4, 4).ToArray());
        }
    }
}
