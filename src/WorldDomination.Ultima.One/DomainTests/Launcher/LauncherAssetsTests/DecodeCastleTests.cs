namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherAssetsTests;

public sealed class DecodeCastleTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 16_192)]
    [InlineData(VideoAdapter.Ega, 32_000)]
    public void DecodeCastle_GivenAPaddedPicture_ShouldIgnoreTheTrailingBytes(VideoAdapter adapter, int used)
    {
        // Arrange.
        var padded = new byte[used + 600];
        padded[used - 1] = 3;
        padded.AsSpan(used).Fill(255);

        // Act.
        var pixels = LauncherAssets.DecodeCastle(padded, adapter);

        // Assert.
        pixels.Length.ShouldBe(320 * 200);
        pixels[^1].ShouldBe((byte)3);
    }
}
