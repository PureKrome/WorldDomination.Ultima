namespace WorldDomination.Ultima.Shared.PresentationTests.ProductVersionTests;

public sealed class LabelTests
{
    [Fact]
    public void Label_GivenAWord_ShouldPrefixTheWord() => ProductVersion.Label("0.1.0").ShouldBe("Version 0.1.0");
}
