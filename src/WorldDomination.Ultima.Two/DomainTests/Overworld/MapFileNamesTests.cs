using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class MapFileNamesTests
{
    [Fact]
    public void ForLoad_EraFamily_UsesTheXLetterAndTwoDigits()
    {
        // Arrange and act.
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPX20", "MONX20", "TLKX20"));
    }

    [Fact]
    public void ForLoad_PlanetFamily_UsesTheGLetter()
    {
        // Arrange and act.
        var names = MapFileNames.ForLoad(MapFileFamily.Planet, 9, 3);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPG93", "MONG93", "TLKG93"));
    }

    [Fact]
    public void ForSave_AlwaysUsesTheEraLetter()
    {
        // Arrange and act.
        var names = MapFileNames.ForSave(4, 1);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPX41", "MONX41", "TLKX41"));
    }

    [Fact]
    public void ForLoad_ValueAboveNine_IsAByteAddOverTheDigitBase()
    {
        // Arrange and act: 0x30 + 10 is ':' (0x3a), as the ADC AL,0x30 in the original makes it.
        var names = MapFileNames.ForLoad(MapFileFamily.Planet, 10, 0);

        // Assert.
        names.Map.ShouldBe("MAPG:0");
    }

    [Fact]
    public void Player_Name_IsThePlayerFile()
    {
        // Arrange, act and assert.
        MapFileNames.Player.ShouldBe("PLAYER");
    }
}
