using static WorldDomination.Ultima.One.DomainTests.Saves.SaveLocationTests.SaveLocationFixture;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SaveLocationTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenAnAbsoluteFolder_ShouldAppendTheGamesSavesFolder() =>
        SaveLocation.Resolve(Root).ShouldBe(Path.Combine(Root, "WorldDomination.Ultima", "One", "Saves"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/folder")]
    public void Resolve_GivenAMissingOrRelativeFolder_ShouldBeNull(string? localData) => SaveLocation.Resolve(localData).ShouldBeNull();

    [Fact]
    public void Resolve_GivenAnyFolder_ShouldNeverTouchTheFileSystem()
    {
        _ = SaveLocation.ResolveSavedGames(Root);
        _ = SaveLocation.Resolve(Root);

        Directory.Exists(Root).ShouldBeFalse();
    }
}
