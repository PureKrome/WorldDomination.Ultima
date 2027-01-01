using System.Reflection;

namespace WorldDomination.Ultima.Shared.PresentationTests.ProductVersionTests;

public sealed class CurrentTests
{
    [Fact]
    public void Current_GivenTheAssembly_ShouldBeTheAssemblyVersionWithoutTheCommit()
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
}
