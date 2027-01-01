using static WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests.SidePanelMapFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests;

/// <summary>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</summary>
public sealed class MapTests
{
    [Fact]
    public void Map_GivenADungeon_ShouldDrawTheSeenCellsAndThePlayerFacingSouth()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        harness.StartOut(InDungeon());
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();

        // Act.
        var composer = Composed(harness, panel);

        // Assert. Cell (x, y) is 16 pixels square from the origin; (1,1) is the ladder up and the player's cell.
        shown.Position.ShouldBe((1, 1));
        shown.Facing.ShouldBe(OutDirection.South);
        Pixel(composer, OriginX + 16 + 4, OriginY + 16 + 6).ShouldBe(Player);
        Pixel(composer, OriginX + 16 + 8, OriginY + 16 + 8).ShouldBe(Player);
        Pixel(composer, OriginX + 0 * 16 + 8, OriginY + 16 + 8).ShouldBe(Wall); // The wall ring beside the entry.
        Pixel(composer, OriginX + 9 * 16 + 8, OriginY + 9 * 16 + 8).ShouldBe(PanelFill); // Never seen.
    }

    [Fact]
    public void Map_GivenTheDungeonWasLeft_ShouldBeTheLastLevelWithNoPlayerAndThePanelShouldHideIt()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        var session = InDungeon();
        _ = session.NavigateDungeon(DungeonCommand.Climb);

        // Act.
        harness.StartOut(session);
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();

        // Assert.
        session.Zone.ShouldBe(OutZone.Overworld);
        shown.Position.ShouldBeNull();
        shown.Facing.ShouldBeNull();
        shown.Map.At(1, 1).ShouldBe(DungeonMapFeature.LadderUp);
        panel.ShowsMap.ShouldBeFalse();
    }

    [Fact]
    public void Map_GivenDoorsAndFloor_ShouldDrawEachInItsOwnColour()
    {
        // Arrange. Turn from the entry to face east so the first door of the layout is in sight.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        var session = InDungeon();
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        harness.StartOut(session);
        var map = OverlayNotebook.Map(harness.Out)!.Map;
        var composer = Composed(harness, panel);

        // Act.
        var colours = new List<(DungeonMapFeature Feature, int Pixel)>();
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                colours.Add((map.At(x, y), Pixel(composer, OriginX + x * 16 + 2, OriginY + y * 16 + 2)));
            }
        }

        // Assert.
        colours.ShouldContain(cell => cell.Feature == DungeonMapFeature.Door);
        colours.Where(cell => cell.Feature == DungeonMapFeature.Wall).ShouldAllBe(cell => cell.Pixel == Wall);
        colours.Where(cell => cell.Feature is DungeonMapFeature.Open or DungeonMapFeature.LadderUp).ShouldAllBe(cell => cell.Pixel == Floor);
        colours.Where(cell => cell.Feature == DungeonMapFeature.Door).ShouldAllBe(cell => cell.Pixel == Door);
        colours.Where(cell => cell.Feature == DungeonMapFeature.Unseen).ShouldAllBe(cell => cell.Pixel == PanelFill);
    }

    [Fact]
    public void Map_GivenALadder_ShouldDrawItInTheLadderColour()
    {
        // Arrange. Step off the entry ladder so the player no longer covers it.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        var session = InDungeon();
        _ = session.NavigateDungeon(DungeonCommand.Forward);
        harness.StartOut(session);
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();

        // Act.
        var composer = Composed(harness, panel);

        // Assert. The ladder's left rail runs down x + 4 of its cell.
        shown.Position.ShouldNotBe((1, 1));
        Pixel(composer, OriginX + 16 + 4, OriginY + 16 + 6).ShouldBe(Ladder);
    }

    [Fact]
    public void Map_GivenAForceFieldInView_ShouldDrawARedEqualsOnDarkRedWithALegendEntry()
    {
        // Arrange. Character seed 3 at (48, 11): level 1 has a force field at (1, 4), in view from the entry facing south (#187).
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 3);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        harness.StartOut(session);
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();

        // Act.
        var composer = Composed(harness, panel);
        var legend = FrameComposer.MapLegend(shown, null);

        // Assert. The solid test glyph fills the letter's 8 x 8 cell in the middle of the 16-pixel map cell.
        shown.Map.At(1, 4).ShouldBe(DungeonMapFeature.ForceField);
        Pixel(composer, OriginX + 16 + 8, OriginY + 4 * 16 + 8).ShouldBe(0xff5555);
        Pixel(composer, OriginX + 16 + 2, OriginY + 4 * 16 + 2).ShouldBe(0x550000);
        legend.ShouldContain(('=', 0xff5555, "force field"));
    }
}
