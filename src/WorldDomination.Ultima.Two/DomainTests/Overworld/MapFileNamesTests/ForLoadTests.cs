namespace WorldDomination.Ultima.Two.DomainTests.Overworld.MapFileNamesTests;

public sealed class ForLoadTests
{
    [Fact]
    public void ForLoad_GivenTheEraFamily_ShouldUseTheXLetterAndTwoDigits()
    {
        // Arrange and act.
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPX20", "MONX20", "TLKX20"));
    }

    [Fact]
    public void ForLoad_GivenThePlanetFamily_ShouldUseTheGLetter()
    {
        // Arrange and act.
        var names = MapFileNames.ForLoad(MapFileFamily.Planet, 9, 3);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPG93", "MONG93", "TLKG93"));
    }

    [Fact]
    public void ForLoad_GivenAValueAboveNine_ShouldBeAByteAddOverTheDigitBase()
    {
        // Arrange and act: 0x30 + 10 is ':' (0x3a), as the ADC AL,0x30 in the original makes it.
        var names = MapFileNames.ForLoad(MapFileFamily.Planet, 10, 0);

        // Assert.
        names.Map.ShouldBe("MAPG:0");
    }
}
