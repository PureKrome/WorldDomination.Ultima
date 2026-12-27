using System.Reflection;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.Shared.PresentationTests;

public sealed class ProductVersionTests
{
    [Theory]
    [InlineData("0.1.0", "0.1.0")]
    [InlineData("0.1.0+abc123", "0.1.0")]
    [InlineData("0.2.0-rc1+abc123", "0.2.0-rc1")]
    [InlineData(" 1.0.0 ", "1.0.0")]
    [InlineData("", "0.0.0")]
    [InlineData("+abc", "0.0.0")]
    [InlineData(null, "0.0.0")]
    public void Clean_StripsTheCommitSuffix(string? informational, string expected) =>
        ProductVersion.Clean(informational).ShouldBe(expected);

    [Fact]
    public void Current_IsTheAssemblyVersionWithoutTheCommit()
    {
        // Arrange: the committed value is a placeholder and release CI replaces it, so compare with the attribute, not a literal.
        string? attribute = typeof(ProductVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Act.
        string current = ProductVersion.Current;

        // Assert.
        current.ShouldBe(ProductVersion.Clean(attribute));
        current.ShouldNotContain('+');
        current.ShouldNotBeEmpty();
    }

    [Fact]
    public void Label_PrefixesTheWord() => ProductVersion.Label("0.1.0").ShouldBe("Version 0.1.0");
}
