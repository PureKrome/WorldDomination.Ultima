using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Overworld.MapFileNamesTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class ForSaveTests
{
    [Fact]
    public void ForSave_GivenAnyFamily_ShouldAlwaysUseTheEraLetter()
    {
        var set = MapFileNames.ForSave(4, 1);

        set.ShouldBe(new MapFileSet("MAPX41", "MONX41", "TLKX41"));
    }
}
