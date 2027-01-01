namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

public sealed class DecodeEndingTests
{
    [Fact]
    public void DecodeEnding_GivenAPackedImage_ShouldUseTheDs08bbMaskOrderAndRowWidth()
    {
        // Arrange. DS:08bb holds 80 40 20 10 08 04 02 01, so the most significant bit is the leftmost pixel.
        var packed = new byte[6720];
        packed[0] = 0x84;
        packed[40] = 1;

        // Act.
        var pixels = MondainArena.DecodeEnding(packed).ShouldNotBeNull();

        // Assert.
        pixels.Length.ShouldBe(320 * 168);
        pixels.AsSpan(0, 8).ToArray().ShouldBe(new byte[] { 1, 0, 0, 0, 0, 1, 0, 0 });
        pixels[327].ShouldBe((byte)1);
        pixels[319].ShouldBe((byte)0);
        MondainArena.DecodeEnding(packed.AsSpan(1)).ShouldBeNull();
    }
}
