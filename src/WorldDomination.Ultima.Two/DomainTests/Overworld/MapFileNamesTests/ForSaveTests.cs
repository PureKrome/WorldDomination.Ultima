namespace WorldDomination.Ultima.Two.DomainTests.Overworld.MapFileNamesTests;

public sealed class ForSaveTests
{
    [Fact]
    public void ForSave_GivenAnyFamily_ShouldAlwaysUseTheEraLetter()
    {
        // Arrange and act.
        var names = MapFileNames.ForSave(4, 1);

        // Assert.
        names.ShouldBe(new MapFileSet("MAPX41", "MONX41", "TLKX41"));
    }
}
