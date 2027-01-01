using static WorldDomination.Ultima.Two.DomainTests.Talk.TlkTextTests.HelperFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Talk.TlkTextTests;

public sealed class TryGetTests
{
    [Theory]
    [InlineData(1, "ONE")]
    [InlineData(2, "TWO")]
    public void TryGet_GivenANumberInsideTheBlock_ShouldReturnThatString(int number, string expected)
    {
        // Act.
        bool found = TlkText.TryGet(Block, number, out string text);

        // Assert.
        found.ShouldBeTrue();
        text.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(200)]
    public void TryGet_GivenNumberZeroOrPastTheStrings_ShouldRefuseIt(int number)
    {
        // Act.
        bool found = TlkText.TryGet(Block, number, out string text);

        // Assert.
        found.ShouldBeFalse();
        text.ShouldBeEmpty();
    }

    [Fact]
    public void TryGet_GivenAStringWithoutATerminatorInsideTheBlock_ShouldRefuseIt()
    {
        // Arrange.
        byte[] block = [0, .. "NOEND"u8];

        // Act.
        bool found = TlkText.TryGet(block, 1, out _);

        // Assert.
        found.ShouldBeFalse();
    }

    [Fact]
    public void TryGet_GivenCarriageReturnsAndHighBits_ShouldBecomeNewLinesAndPlainCharacters()
    {
        // Arrange.
        byte[] block = [0, (byte)'A', 0x0d, (byte)'B', 0x8d, (byte)('C' | 0x80), 0];

        // Act.
        TlkText.TryGet(block, 1, out string text);

        // Assert.
        text.ShouldBe("A\nB\nC");
    }
}
