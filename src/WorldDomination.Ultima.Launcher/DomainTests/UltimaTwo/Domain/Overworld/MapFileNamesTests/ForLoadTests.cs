using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Overworld.MapFileNamesTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class ForLoadTests
{
    [Fact]
    public void ForLoad_GivenTheEraFamily_ShouldUseTheXLetterAndAddTheDigitBase()
    {
        var set = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);

        set.ShouldBe(new MapFileSet("MAPX20", "MONX20", "TLKX20"));
    }

    [Fact]
    public void ForLoad_GivenThePlanetFamily_ShouldUseTheGLetter()
    {
        var set = MapFileNames.ForLoad(MapFileFamily.Planet, 1, 3);

        set.ShouldBe(new MapFileSet("MAPG13", "MONG13", "TLKG13"));
    }
}
