namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class MapLegendTests
{
    [Fact]
    public void MapLegend_GivenNoLettersOnTheMap_ShouldBeEmpty()
    {
        // Arrange.
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        var shown = OverlayNotebook.Map(session).ShouldNotBeNull();

        // Act.
        var legend = FrameComposer.MapLegend(shown, null);

        // Assert. Without reveals and with no secret door found, the map draws no letters.
        legend.ShouldBeEmpty();
    }
}
