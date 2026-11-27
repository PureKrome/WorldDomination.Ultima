using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.
/// </summary>
public sealed class SidePanelMapTests
{
    private const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "video", "label": "Video adapter", "kind": "choice", "scope": "liveWithReload", "default": "ega",
              "choices": [ { "value": "cga", "label": "CGA" }, { "value": "ega", "label": "EGA" } ] },
            { "id": "dungeonMap", "label": "Dungeon map", "kind": "bool", "scope": "live", "default": false },
            { "id": "questLog", "label": "Quest log", "kind": "bool", "scope": "live", "default": false }
          ]
        }
        """;

    private const string BothOn = """{ "dungeonMap": true, "questLog": true }""";
    private const int PanelFill = 0x0000aa, Title = 0xffff55, Good = 0x55ff55;
    private const int Wall = 0xaaaaaa, Floor = 0x000066, Door = 0xaa5500, Ladder = 0x55ff55, Player = 0xffff55;

    // The side panel's map grid: 11 cells of 16 pixels, centred in the 256-pixel panel, from text row 5.
    private const int OriginX = (SidePanelBuffer.Width - 11 * 16) / 2, OriginY = 5 * 8;

    // The side panel's text: two columns in, 28 columns wide; the quest lines start two rows under the quest title.
    private const int TextLeft = 2, TextColumns = SidePanelBuffer.Columns - 4;

    private static HostKeyEvent K(HostKey key) => new(key);

    private static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null, bool slots = false)
    {
        var harness = new OverlayHarness(Descriptor, settings);
        if (slots)
        {
            string saves = Path.Combine(harness.Scratch.FullName, "saves");
            string install = Path.Combine(harness.Scratch.FullName, "install");
            Directory.CreateDirectory(saves);
            Directory.CreateDirectory(install);
            harness.Overlay.Slots = new PlayerSlotStorage(saves, install);
        }

        var panel = new SidePanel(harness.Overlay);
        harness.Router.Panel = panel;
        return (harness, panel);
    }

    private static OutSession InDungeon()
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        return session;
    }

    private static OutSession WithQuests()
    {
        byte[] record = SyntheticScenes.Record(39, 39);
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 0xffff); // Lord British's castle: in progress.
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 1); // The Black Dragon's castle: done.
        return SyntheticScenes.Out(record);
    }

    private static FrameComposer Composed(OverlayHarness harness, SidePanel panel)
    {
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        composer.ComposeSidePanel(panel);
        return composer;
    }

    private static int Pixel(FrameComposer composer, int x, int y) => composer.Panel.Pixels[y * SidePanelBuffer.Width + x];

    [Fact]
    public void Pages_BothSettingsOnWithSlots_AreJustOptionsAndSlots()
    {
        // Arrange.
        var (harness, _) = Panel(BothOn, slots: true);
        using var scope = harness;

        // Act.
        var pages = harness.Overlay.Pages;

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.SaveSlots]);
        harness.Overlay.DungeonMapEnabled.ShouldBeTrue();
        harness.Overlay.QuestLogEnabled.ShouldBeTrue();
    }

    [Fact]
    public void Tab_BothSettingsOnAndNoOtherPage_StaysOnTheOptions()
    {
        // Arrange.
        var (harness, _) = Panel(BothOn);
        using var scope = harness;
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Overlay.PressKey(K(HostKey.PageUp));

        // Assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void Option_TurnedOnAfterExploring_SavesItAndShowsTheEarlierMapInThePanelAtOnce()
    {
        // Arrange. The map is recorded while the setting is off.
        var (harness, panel) = Panel();
        using var scope = harness;
        harness.StartOut(InDungeon());
        harness.Overlay.Open();
        var pagesBefore = harness.Overlay.Pages.ToList();
        bool shownBefore = panel.ShowsMap;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down)); // Dungeon map (video is the first line).
        harness.Overlay.PressKey(K(HostKey.Right));
        var composer = Composed(harness, panel);

        // Assert.
        shownBefore.ShouldBeFalse();
        panel.ShowsMap.ShouldBeTrue();
        harness.Overlay.Pages.ShouldBe(pagesBefore);
        (harness.SettingsFileText ?? string.Empty).ShouldContain("dungeonMap");
        Pixel(composer, OriginX + 0 * 16 + 8, OriginY + 16 + 8).ShouldBe(Wall);
    }

    [Fact]
    public void Map_InADungeon_DrawsTheSeenCellsAndThePlayerFacingSouth()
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
    public void Map_AfterLeavingTheDungeon_IsTheLastLevelWithNoPlayerAndThePanelHidesIt()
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
    public void Map_DoorsAndFloor_AreDrawnInTheirOwnColours()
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

    [Theory]
    [InlineData(OutDirection.North)]
    [InlineData(OutDirection.South)]
    [InlineData(OutDirection.East)]
    [InlineData(OutDirection.West)]
    public void Map_PlayerArrow_PointsTheWayThePlayerFaces(OutDirection facing)
    {
        // Arrange. Stand at (1,1) and turn; Turn commands reach every facing.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;
        var session = InDungeon();
        while (session.DungeonFacing != facing)
        {
            _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        }

        harness.StartOut(session);
        var composer = Composed(harness, panel);
        int x = OriginX + 16, y = OriginY + 16;

        // Act. The arrow is eleven pixels long: a narrow apex on the side it faces and a wide base opposite.
        bool Yellow(int dx, int dy) => Pixel(composer, x + dx, y + dy) == Player;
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
    public void Map_Ladder_IsDrawnInTheLadderColour()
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
    public void Map_ForceFieldInView_IsARedEqualsOnDarkRedWithALegendEntry()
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

    [Fact]
    public void MapCaption_IsTheGameNameAndLevelAndTheFacingTheGameLabel()
    {
        // Arrange.
        var session = InDungeon();

        // Act.
        string name = OutSession.DungeonName(48, 11);
        string level = OutSession.DungeonLevelText(session.DungeonFloor!.Value);

        // Assert.
        name.ShouldBe("The Unholy Hole");
        level.ShouldBe("Level  1");
        session.DungeonFacingLabel!.Trim().ShouldBe("South");
    }

    [Fact]
    public void QuestLines_InProgressAndDone_AreWordedOnlyWithGameStrings()
    {
        // Arrange.
        var session = WithQuests();

        // Act.
        var lines = OverlayNotebook.OpenFirstQuestLines(session, 60);

        // Assert. The markers are the only host text.
        lines.Select(line => line.Text).ShouldBe(
        [
            "[ ] The Castle of Lord British",
            "    Go forth and find The Grave of the Lost Soul",
            "[x] The Black Dragon's Castle",
            "    Go now and kill a Lich",
            "    completed thy quest."
        ]);
        lines.Select(line => line.Kind).ShouldBe(
        [
            QuestLineKind.OpenHeading,
            QuestLineKind.Body,
            QuestLineKind.DoneHeading,
            QuestLineKind.Body,
            QuestLineKind.Body
        ]);
    }

    [Fact]
    public void QuestLog_InThePanel_ColoursOpenAndDoneHeadings()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "questLog": true }""");
        using var scope = harness;
        harness.StartOut(WithQuests());
        var lines = OverlayNotebook.OpenFirstQuestLines(harness.Out, TextColumns);
        int done = lines.ToList().FindIndex(line => line.Kind == QuestLineKind.DoneHeading);

        // Act.
        var composer = Composed(harness, panel);

        // Assert. The quest title is row 1 and the lines start at row 3.
        Pixel(composer, TextLeft * 8 + 4, 3 * 8 + 4).ShouldBe(Title);
        Pixel(composer, TextLeft * 8 + 4, (3 + done) * 8 + 4).ShouldBe(Good);
    }
}
