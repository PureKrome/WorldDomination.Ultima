using WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests;
using WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;
using static WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests.SidePanelStatsFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests.SidePanelMapFixture;
using static WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests.SidePanelFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>
/// <para>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</para>
/// <para>The side panel's turn counter and overworld coordinates lines: when each shows and what it says.</para>
/// <para>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</para>
/// </summary>
public sealed class ComposeSidePanelTests
{
    [Theory]
    [InlineData(OutDirection.North)]
    [InlineData(OutDirection.South)]
    [InlineData(OutDirection.East)]
    [InlineData(OutDirection.West)]
    public void ComposeSidePanel_GivenAPlayerFacingAnyDirection_ShouldPointTheArrowTheWayThePlayerFaces(OutDirection facing)
    {
        // Arrange. Stand at (1,1) and turn; Turn commands reach every facing.
        var (harness, panel) = SidePanelMapFixture.Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        var session = SidePanelMapFixture.InDungeon();
        while (session.DungeonFacing != facing)
        {
            _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        }

        harness.StartOut(session);
        var composer = SidePanelMapFixture.Composed(harness, panel);
        int x = OriginX + 16, y = OriginY + 16;

        // Act. The arrow is eleven pixels long: a narrow apex on the side it faces and a wide base opposite.
        bool Yellow(int dx, int dy) => SidePanelMapFixture.Pixel(composer, x + dx, y + dy) == SidePanelMapFixture.Player;
        var (apexMiddle, apexCorner, baseCorner) = facing switch
        {
            OutDirection.North => (Yellow(8, 3), Yellow(3, 3), Yellow(3, 13)),
            OutDirection.South => (Yellow(8, 13), Yellow(3, 13), Yellow(3, 3)),
            OutDirection.West => (Yellow(3, 8), Yellow(3, 3), Yellow(13, 3)),
            _ => (Yellow(13, 8), Yellow(13, 3), Yellow(3, 3))
        };

        // Assert.
        apexMiddle.ShouldBeTrue();
        apexCorner.ShouldBeFalse();
        baseCorner.ShouldBeTrue();
    }

    [Fact]
    public void ComposeSidePanel_GivenTheQuestLog_ShouldColourOpenAndDoneHeadings()
    {
        // Arrange.
        var (harness, panel) = SidePanelMapFixture.Panel("""{ "questLog": true }""");
        using var scope = harness;
        harness.StartOut(SidePanelMapFixture.WithQuests());
        var lines = OverlayNotebook.OpenFirstQuestLines(harness.Out, TextColumns);
        int done = lines.ToList().FindIndex(line => line.Kind == QuestLineKind.DoneHeading);

        // Act.
        var composer = SidePanelMapFixture.Composed(harness, panel);

        // Assert. The quest title is row 1 and the lines start at row 3.
        SidePanelMapFixture.Pixel(composer, TextLeft * 8 + 4, 3 * 8 + 4).ShouldBe(SidePanelMapFixture.Title);
        SidePanelMapFixture.Pixel(composer, TextLeft * 8 + 4, (3 + done) * 8 + 4).ShouldBe(Good);
    }

    [Fact]
    public void ComposeSidePanel_GivenTheOverworld_ShouldShowTheTurnCounterAndThePosition()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel(SidePanelStatsFixture.BothOn);
        using var scope = harness;
        harness.StartOut(Overworld());

        // Act.
        string drawn = Drawn(harness, panel);

        // Assert.
        panel.IsVisible.ShouldBeTrue();
        drawn.ShouldContain("Turns:1234");
        drawn.ShouldContain("X:48Y:11");
    }

    [Fact]
    public void ComposeSidePanel_GivenADungeon_ShouldShowTheTurnCounterButNotThePosition()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel(SidePanelStatsFixture.BothOn);
        using var scope = harness;
        harness.StartOut(SidePanelStatsFixture.InDungeon());

        // Act.
        string drawn = Drawn(harness, panel);

        // Assert.
        panel.ShowsTurns.ShouldBeTrue();
        panel.ShowsCoordinates.ShouldBeFalse();
        drawn.ShouldContain("Turns:");
        drawn.ShouldNotContain("X:");
    }

    [Fact]
    public void ComposeSidePanel_GivenOnlyCoordinatesOn_ShouldShowThePositionAlone()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel("""{ "coordinates": true }""");
        using var scope = harness;
        harness.StartOut(Overworld());

        // Act.
        string drawn = Drawn(harness, panel);

        // Assert.
        panel.IsVisible.ShouldBeTrue();
        drawn.ShouldContain("X:48Y:11");
        drawn.ShouldNotContain("Turns:");
    }

    [Fact]
    public void ComposeSidePanel_GivenBothLines_ShouldSitAboveABlankRowOverTheFooter()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel(SidePanelStatsFixture.BothOn);
        using var scope = harness;
        harness.StartOut(Overworld());
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeSidePanel(panel);

        // Assert.
        SidePanelStatsFixture.Pixel(composer, 2 * 8 + 4, (Footer - 3) * 8 + 4).ShouldBe(SidePanelStatsFixture.Text);
        SidePanelStatsFixture.Pixel(composer, 2 * 8 + 4, (Footer - 2) * 8 + 4).ShouldBe(SidePanelStatsFixture.Text);
        SidePanelStatsFixture.Pixel(composer, 2 * 8 + 4, (Footer - 1) * 8 + 4).ShouldBe(Fill);
    }

    [Fact]
    public void ComposeSidePanel_GivenTheQuestLogAndBothLines_ShouldLeaveABlankRowAboveTheLines()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel("""{ "questLog": true, "turnCount": true, "coordinates": true }""");
        using var scope = harness;
        harness.StartOut(Overworld());
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeSidePanel(panel);

        // Assert.
        panel.ShowsQuests.ShouldBeTrue();
        SidePanelStatsFixture.Pixel(composer, 2 * 8 + 4, (Footer - 4) * 8 + 4).ShouldBe(Fill);
        SidePanelStatsFixture.Pixel(composer, 2 * 8 + 4, (Footer - 3) * 8 + 4).ShouldBe(SidePanelStatsFixture.Text);
    }

    [Fact]
    public void ComposeSidePanel_GivenADungeonWithBothOptions_ShouldDrawTheMapWithThePlayerAboveTheQuestTitle()
    {
        // Arrange.
        var (harness, panel) = SidePanelFixture.Panel(SidePanelFixture.BothOn);
        using var scope = harness;
        harness.StartOut(SidePanelFixture.InDungeon());

        // Act.
        var composer = SidePanelFixture.Composed(harness, panel);

        // Assert. The 176-pixel grid is centred (x 40) from row 5; the player stands on (1,1); the quest title follows the grid.
        const int originX = 40, originY = 5 * 8;
        SidePanelFixture.Pixel(composer, 2 * 8 + 4, 1 * 8 + 4).ShouldBe(SidePanelFixture.Title);
        SidePanelFixture.Pixel(composer, originX + 16 + 8, originY + 16 + 8).ShouldBe(SidePanelFixture.Player);
        SidePanelFixture.Pixel(composer, originX + 8, originY + 16 + 8).ShouldBe(SidePanelFixture.Wall);
        SidePanelFixture.Pixel(composer, 2 * 8 + 4, (5 + 22 + 1) * 8 + 4).ShouldBe(SidePanelFixture.Title);
    }

    [Fact]
    public void ComposeSidePanel_GivenTheOverworldWithNoQuests_ShouldPutTheQuestTitleOnTopAndSayNone()
    {
        // Arrange.
        var (harness, panel) = SidePanelFixture.Panel(SidePanelFixture.BothOn);
        using var scope = harness;
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));

        // Act.
        var composer = SidePanelFixture.Composed(harness, panel);

        // Assert.
        SidePanelFixture.Pixel(composer, 2 * 8 + 4, 1 * 8 + 4).ShouldBe(SidePanelFixture.Title);
        SidePanelFixture.Pixel(composer, 2 * 8 + 4, 3 * 8 + 4).ShouldBe(Grey);
    }
}
