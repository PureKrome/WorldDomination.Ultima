namespace WorldDomination.Ultima.Two.DomainTests.Space.StarFieldTests;

public sealed class NextGeneratorByteTests
{
    [Fact]
    public void NextGeneratorByte_GivenTheSeed_ShouldFollowTheSixDigitRecurrence()
    {
        // Arrange: 6d5b seeds the pair 0x3b, 0x67; each draw is first + 9 + second + carry of the first add, and the old first becomes the second.
        var stars = new StarField();

        // Act.
        byte[] draws = [stars.NextGeneratorByte(), stars.NextGeneratorByte(), stars.NextGeneratorByte(), stars.NextGeneratorByte()];

        // Assert: 3b+9+67 = ab; ab+9+3b = ef; ef+9+ab = 1a3 -> a3; a3+9+ef = 19b -> 9b.
        draws.ShouldBe([0xab, 0xef, 0xa3, 0x9b]);
    }
}
