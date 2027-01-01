namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceKeyboardTests;

public sealed class DecodeTests
{
    [Theory]
    [InlineData(0, false, "NoKey")]
    [InlineData(1, false, "Left")]
    [InlineData(2, false, "Right")]
    [InlineData(3, false, "Up")]
    [InlineData(4, false, "Down")]
    [InlineData((int)'v', false, "ToggleView")]
    [InlineData((int)'f', true, "Fire")]
    [InlineData((int)'H', true, "Hyperjump")]
    [InlineData((int)'i', false, "Scan")]
    [InlineData((int)'n', true, "ToggleSound")]
    [InlineData((int)'z', true, "Stats")]
    [InlineData((int)'Q', false, "InvalidInSpace")]
    [InlineData((int)'M', false, "Unknown")]
    [InlineData((int)'1', true, "Speed")]
    [InlineData((int)'8', false, "Unknown")]
    [InlineData((int)'8', true, "Speed")]
    [InlineData((int)'9', true, "Unknown")]
    [InlineData((int)' ', false, "Pass")]
    [InlineData(27, false, "Escape")]
    public void Decode_GivenADosByte_ShouldUseTheSpaceDispatch(int key, bool frontView, string expected)
    {
        // Arrange.
        byte dosKey = (byte)key;

        // Act.
        var command = SpaceKeyboard.Decode(dosKey, frontView);

        // Assert.
        command.ToString().ShouldBe(expected);
    }
}
