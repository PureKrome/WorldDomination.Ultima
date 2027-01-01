namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.GogLocatorTests;

public sealed class IsUltimaOneTests
{
    [Theory]
    [InlineData("Ultima 1", true)]
    [InlineData("Ultima I", true)]
    [InlineData("Ultima\u2122 I: The First Age of Darkness", true)]
    [InlineData("Ultima 1 - The First Age of Darkness", true)]
    [InlineData("ULTIMA I", true)]
    [InlineData("Ultima II", false)]
    [InlineData("Ultima III: Exodus", false)]
    [InlineData("Ultima IV: Quest of the Avatar", false)]
    [InlineData("Ultima 10", false)]
    [InlineData("Ultima Online", false)]
    [InlineData("Wing Commander", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsUltimaOne_GivenGameNames_ShouldMatchOnlyUltimaOne(string? name, bool expected)
    {
        // Arrange and act.
        bool result = GogLocator.IsUltimaOne(name);

        // Assert.
        result.ShouldBe(expected);
    }
}
