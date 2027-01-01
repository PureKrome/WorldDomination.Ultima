namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class ShowWorldMapTests : GameSessionTestsBase
{
    [Fact]
    public void ShowWorldMap_GivenTheTitleScreen_ShouldOpenNoMap()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = NewSession(null);

        // Act.
        session.ShowWorldMap();
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }
}
