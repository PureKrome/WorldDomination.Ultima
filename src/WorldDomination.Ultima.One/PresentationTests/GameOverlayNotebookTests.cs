using System.Text;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The "Dungeon map" and "Quest log" overlay pages (#164): availability by setting, the Tab cycle, and what each page draws.</summary>
public sealed class GameOverlayNotebookTests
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

    private const int PanelFill = 0x0000aa, Title = 0xffff55, Grey = 0x8c8cb4, Note = 0xaaaaaa, Good = 0x55ff55;
    private const int Wall = 0xaaaaaa, Floor = 0x000066, Door = 0xaa5500, Ladder = 0x55ff55, Player = 0xffff55;

    private static HostKeyEvent K(HostKey key) => new(key);

    private static OverlayHarness Harness(string? settings = null, bool slots = false)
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

        return harness;
    }

    private static OutSession InDungeon()
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        return session;
    }

    private static List<OverlayPage> Cycle(OverlayHarness harness, HostKey key, int presses)
    {
        List<OverlayPage> pages = [harness.Overlay.Page];
        for (int i = 0; i < presses; i++)
        {
            harness.Overlay.PressKey(K(key));
            pages.Add(harness.Overlay.Page);
        }

        return pages;
    }

    private static (FrameComposer Composer, int Left, int Top) Composed(OverlayHarness harness, int lines)
    {
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        composer.ComposeOverlay(harness.Overlay);
        int rows = lines + 2;
        return (composer, (OverlayBuffer.Columns - 64) / 2, (OverlayBuffer.Rows - rows) / 2);
    }

    private static int Pixel(FrameComposer composer, int x, int y) => composer.Overlay.Pixels[y * OverlayBuffer.Width + x];

    [Fact]
    public void Pages_BothSettingsOffWithSlots_AreJustOptionsAndSlots()
    {
        // Arrange.
        using var harness = Harness(slots: true);

        // Act.
        var pages = harness.Overlay.Pages;

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.SaveSlots]);
        harness.Overlay.DungeonMapEnabled.ShouldBeFalse();
        harness.Overlay.QuestLogEnabled.ShouldBeFalse();
    }

    [Fact]
    public void Tab_BothSettingsOnWithSlots_CyclesOptionsSlotsMapQuestLog()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true, "questLog": true }""", slots: true);
        harness.Overlay.Open();

        // Act.
        var pages = Cycle(harness, HostKey.Tab, 4);

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.SaveSlots, OverlayPage.DungeonMap, OverlayPage.QuestLog, OverlayPage.Options]);
    }

    [Fact]
    public void PageUp_CyclesBackwards()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true, "questLog": true }""", slots: true);
        harness.Overlay.Open();

        // Act.
        var pages = Cycle(harness, HostKey.PageUp, 3);

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.QuestLog, OverlayPage.DungeonMap, OverlayPage.SaveSlots]);
    }

    [Theory]
    [InlineData("""{ "dungeonMap": true }""", OverlayPage.DungeonMap)]
    [InlineData("""{ "questLog": true }""", OverlayPage.QuestLog)]
    public void Tab_OneSettingOnWithoutSlots_ReachesThatPageAndBack(string settings, OverlayPage page)
    {
        // Arrange.
        using var harness = Harness(settings);
        harness.Overlay.Open();

        // Act.
        var pages = Cycle(harness, HostKey.Tab, 2);

        // Assert.
        pages.ShouldBe([OverlayPage.Options, page, OverlayPage.Options]);
    }

    [Fact]
    public void Tab_NoPagesBeyondTheOptions_DoesNothing()
    {
        // Arrange.
        using var harness = Harness();
        harness.Overlay.Open();

        // Act.
        var pages = Cycle(harness, HostKey.Tab, 1);

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.Options]);
    }

    [Fact]
    public void Option_TurnedOnAndOffFromTheOptionsPage_AddsAndRemovesThePageAtOnceAndSavesIt()
    {
        // Arrange.
        using var harness = Harness();
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Down)); // Dungeon map (video is the first line).

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        var on = harness.Overlay.Pages.ToList();
        string saved = harness.SettingsFileText ?? string.Empty;
        harness.Overlay.PressKey(K(HostKey.Right));
        var off = harness.Overlay.Pages.ToList();

        // Assert.
        on.ShouldBe([OverlayPage.Options, OverlayPage.DungeonMap]);
        saved.ShouldContain("dungeonMap");
        saved.ShouldContain("true");
        off.ShouldBe([OverlayPage.Options]);
    }

    [Fact]
    public void Escape_OnTheNotebookPages_ClosesTheOverlay_AndOtherKeysAreIgnored()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true, "questLog": true }""");
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Up));
        harness.Overlay.PressKey(K(HostKey.Enter));
        bool stillOpen = harness.Overlay.IsOpen;
        int unchanged = harness.Overlay.Version;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        stillOpen.ShouldBeTrue();
        unchanged.ShouldBe(version);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void MapPage_NothingSeenYet_SaysSoInGreyAndDrawsNoCells()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true }""");
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        int lines = 4 + 22 + 1 + 1 + 1;

        // Act.
        var (composer, left, top) = Composed(harness, lines);

        // Assert. Line 2 holds the host word "(none)", grey.
        Pixel(composer, (left + 2) * 8 + 4, (top + 1 + 2) * 8 + 4).ShouldBe(Grey);
        Pixel(composer, left * 8 + 168 + 3 * 16 + 8, (top + 1 + 4) * 8 + 3 * 16 + 8).ShouldBe(PanelFill);
    }

    [Fact]
    public void MapPage_InADungeon_DrawsTheSeenCellsAndThePlayerFacingSouth()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true }""");
        harness.StartOut(InDungeon());
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();
        int lines = 4 + 22 + 1 + 1 + 1;

        // Act.
        var (composer, left, top) = Composed(harness, lines);

        // Assert. Cell (x, y) is 16 pixels square from the origin; (1,1) is the ladder up and the player's cell.
        int originX = left * 8 + 168, originY = (top + 1 + 4) * 8;
        shown.Position.ShouldBe((1, 1));
        shown.Facing.ShouldBe(OutDirection.South);
        Pixel(composer, originX + 16 + 4, originY + 16 + 6).ShouldBe(Player);
        Pixel(composer, originX + 16 + 8, originY + 16 + 8).ShouldBe(Player);
        Pixel(composer, originX + 0 * 16 + 8, originY + 16 + 8).ShouldBe(Wall); // The wall ring beside the entry.
        Pixel(composer, originX + 9 * 16 + 8, originY + 9 * 16 + 8).ShouldBe(PanelFill); // Never seen.
    }

    [Fact]
    public void MapPage_AfterLeavingTheDungeon_ShowsTheLastLevelWithNoPlayer()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true }""");
        var session = InDungeon();
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        session.Zone.ShouldBe(OutZone.Overworld);
        harness.StartOut(session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        var shown = OverlayNotebook.Map(harness.Out).ShouldNotBeNull();
        int lines = 4 + 22 + 1 + 1 + 1;

        // Act.
        var (composer, left, top) = Composed(harness, lines);

        // Assert.
        shown.Position.ShouldBeNull();
        shown.Facing.ShouldBeNull();
        int originX = left * 8 + 168, originY = (top + 1 + 4) * 8;
        Pixel(composer, originX + 16 + 4, originY + 16 + 6).ShouldBe(Ladder);
        Pixel(composer, originX + 0 * 16 + 8, originY + 16 + 8).ShouldBe(Wall);
    }

    [Fact]
    public void MapPage_EnabledAfterExploring_ShowsEarlierExploration()
    {
        // Arrange. The map is recorded while the setting is off; the page only appears once it is switched on.
        using var harness = Harness();
        harness.StartOut(InDungeon());
        harness.Overlay.Open();
        var before = harness.Overlay.Pages.ToList();
        harness.Overlay.PressKey(K(HostKey.Down));
        harness.Overlay.PressKey(K(HostKey.Right));

        // Act.
        harness.Overlay.PressKey(K(HostKey.Tab));
        var (composer, left, top) = Composed(harness, 4 + 22 + 1 + 1 + 1);

        // Assert.
        before.ShouldBe([OverlayPage.Options, OverlayPage.EditCharacter]); // The edit page is there whenever OUT runs (#165).
        harness.Overlay.Page.ShouldBe(OverlayPage.DungeonMap);
        Pixel(composer, left * 8 + 168 + 0 * 16 + 8, (top + 1 + 4) * 8 + 16 + 8).ShouldBe(Wall);
    }

    [Fact]
    public void Map_DoorsAndFloor_AreDrawnInTheirOwnColours()
    {
        // Arrange. Walk the view from the entry facing east so the first door of the layout is in sight.
        using var harness = Harness("""{ "dungeonMap": true }""");
        var session = InDungeon();
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        harness.StartOut(session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        var map = OverlayNotebook.Map(harness.Out)!.Map;
        var (composer, left, top) = Composed(harness, 4 + 22 + 1 + 1 + 1);
        int originX = left * 8 + 168, originY = (top + 1 + 4) * 8;

        // Act.
        var colours = new List<(DungeonMapFeature Feature, int Pixel)>();
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                colours.Add((map.At(x, y), Pixel(composer, originX + x * 16 + 2, originY + y * 16 + 2)));
            }
        }

        // Assert.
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
        using var harness = Harness("""{ "dungeonMap": true }""");
        var session = InDungeon();
        while (session.DungeonFacing != facing)
        {
            _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        }

        harness.StartOut(session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        var (composer, left, top) = Composed(harness, 4 + 22 + 1 + 1 + 1);
        int x = left * 8 + 168 + 16, y = (top + 1 + 4) * 8 + 16;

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
    public void MapPage_CaptionIsTheGameNameAndLevelAndTheFacingTheGameLabel()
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
    public void QuestLog_NoSession_ShowsTheEmptyWordInGrey()
    {
        // Arrange.
        using var harness = Harness("""{ "questLog": true }""");
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        var (composer, left, top) = Composed(harness, 2 + 1 + 1 + 1 + 1);

        // Assert.
        Pixel(composer, (left + 2) * 8 + 4, (top + 1 + 2) * 8 + 4).ShouldBe(Grey);
    }

    [Fact]
    public void QuestLines_InProgressAndDone_AreWordedOnlyWithGameStrings()
    {
        // Arrange.
        byte[] record = SyntheticScenes.Record(39, 39);
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 0xffff);
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 1);
        var session = SyntheticScenes.Out(record);

        // Act.
        var lines = OverlayNotebook.QuestLines(session);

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
    public void QuestLog_Drawn_ColoursOpenAndDoneHeadings()
    {
        // Arrange.
        using var harness = Harness("""{ "questLog": true }""");
        byte[] record = SyntheticScenes.Record(39, 39);
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 0xffff);
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 1);
        harness.StartOut(SyntheticScenes.Out(record));
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        var (composer, left, top) = Composed(harness, 2 + 5 + 1 + 1 + 1);

        // Assert. Lines 2 and 4 are the headings; the first character of the marker is "[".
        Pixel(composer, (left + 2) * 8 + 4, (top + 1 + 2) * 8 + 4).ShouldBe(Title);
        Pixel(composer, (left + 2) * 8 + 4, (top + 1 + 4) * 8 + 4).ShouldBe(Good);
        Pixel(composer, (left + 2 + 4) * 8 + 4, (top + 1 + 3) * 8 + 4).ShouldNotBe(PanelFill);
    }

    [Fact]
    public void QuestLog_LongHistory_ScrollsWithUpAndDownWithinTheLines()
    {
        // Arrange. A saved sidecar with more rewards than the window holds.
        using var harness = Harness("""{ "questLog": true }""");
        string saves = Path.Combine(harness.Scratch.FullName, "saves");
        string install = Path.Combine(harness.Scratch.FullName, "install");
        Directory.CreateDirectory(saves);
        Directory.CreateDirectory(install);
        var storage = new PlayerSlotStorage(saves, install);
        byte[] record = SyntheticScenes.Record(39, 39);
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, "PLAYER2.U1"), record);
        var history = string.Join(", ", Enumerable.Range(1, 12).Select(i => $$"""{ "castle": {{(i - 1) % 8 + 1}}, "reward": "strength", "value": 2, "turns": {{i}} }"""));
        string json = $$"""{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 4660 }, "questHistory": [ {{history}} ] }""";
        File.WriteAllText(Path.Combine(storage.ActiveDirectory, "PLAYER2.U1" + ".json"), json, new UTF8Encoding(false));
        var session = SyntheticScenes.Out(record, storage);
        harness.StartOut(session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        int total = OverlayNotebook.QuestLines(session).Count;
        int maximum = total - OverlayNotebook.QuestWindow;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Up));
        int atTop = harness.Overlay.QuestScroll;
        for (int i = 0; i < total + 5; i++)
        {
            harness.Overlay.PressKey(K(HostKey.Down));
        }

        int atEnd = harness.Overlay.QuestScroll;
        harness.Overlay.PressKey(K(HostKey.Up));
        int back = harness.Overlay.QuestScroll;
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Assert.
        total.ShouldBeGreaterThan(OverlayNotebook.QuestWindow);
        atTop.ShouldBe(0);
        atEnd.ShouldBe(maximum);
        back.ShouldBe(maximum - 1);
        harness.Overlay.QuestScroll.ShouldBe(0);
    }

    [Fact]
    public void QuestLog_ShortLog_DoesNotScroll()
    {
        // Arrange.
        using var harness = Harness("""{ "questLog": true }""");
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));

        // Assert.
        harness.Overlay.QuestScroll.ShouldBe(0);
    }

    [Fact]
    public void OptionsPage_TabHint_NamesTheNextPage()
    {
        // Arrange.
        using var harness = Harness("""{ "dungeonMap": true }""");
        harness.Overlay.Open();

        // Act.
        var (composer, left, top) = Composed(harness, 2 + 3 + 1 + 2 + 1 + 1);

        // Assert. The hint line is the options' third help line, in the note colour.
        harness.Overlay.NextPage.ShouldBe(OverlayPage.DungeonMap);
        Pixel(composer, (left + 2) * 8 + 4, (top + 1 + 2 + 3 + 1 + 2) * 8 + 4).ShouldBe(Note);
    }
}
