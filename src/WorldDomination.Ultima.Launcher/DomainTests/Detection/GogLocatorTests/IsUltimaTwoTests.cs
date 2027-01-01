namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.GogLocatorTests;

public sealed class IsUltimaTwoTests
{
    [Theory]
    [InlineData("Ultima II", true)]
    [InlineData("Ultima 2", true)]
    [InlineData("Ultima™ II: The Revenge of the Enchantress", true)]
    [InlineData("ULTIMA II", true)]
    [InlineData("Ultima I", false)]
    [InlineData("Ultima III: Exodus", false)]
    [InlineData("Ultima 20", false)]
    [InlineData("Ultima Online", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsUltimaTwo_GivenGameNames_ShouldMatchOnlyUltimaTwo(string? name, bool expected)
    {
        // Arrange and act.
        bool result = GogLocator.IsUltimaTwo(name);

        // Assert.
        result.ShouldBe(expected);
    }
}
