namespace WorldDomination.Ultima.Shared.PresentationTests.ProductVersionTests;

public sealed class CleanTests
{
    [Theory]
    [InlineData("0.1.0", "0.1.0")]
    [InlineData("0.1.0+abc123", "0.1.0")]
    [InlineData("0.2.0-rc1+abc123", "0.2.0-rc1")]
    [InlineData(" 1.0.0 ", "1.0.0")]
    [InlineData("", "0.0.0")]
    [InlineData("+abc", "0.0.0")]
    [InlineData(null, "0.0.0")]
    public void Clean_GivenACommitSuffix_ShouldStripIt(string? informational, string expected) =>
        ProductVersion.Clean(informational).ShouldBe(expected);
}
