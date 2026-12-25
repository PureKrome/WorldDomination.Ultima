using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</summary>
public sealed class SidePanelTests
{
    private const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "dungeonMap", "label": "Dungeon map", "kind": "bool", "scope": "live", "default": false },
            { "id": "questLog", "label": "Quest log", "kind": "bool", "scope": "live", "default": false }
          ]
        }
        """;

    private const string BothOn = """{ "dungeonMap": true, "questLog": true }""";
    private const int Title = 0xffff55, Grey = 0x8c8cb4, Wall = 0xaaaaaa, Player = 0xffff55;

    private static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null)
    {
        var harness = new OverlayHarness(Descriptor, settings);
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
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 1); // Lord British's castle: done.
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 0xffff); // The Black Dragon's castle: in progress.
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
    public void Panel_BothOptionsOff_IsNeverVisible()
    {
        // Arrange.
        var (harness, panel) = Panel();
        using var scope = harness;

        // Act.
        harness.StartOut(InDungeon());

        // Assert.
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void Panel_BothOptionsOnBeforeOut_IsNotVisible()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;

        // Act.
        bool visible = panel.IsVisible;

        // Assert.
        visible.ShouldBeFalse();
    }

    [Fact]
    public void Panel_OnTheOverworld_ShowsQuestsButNotTheMap()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;

        // Act.
        harness.StartOut(WithQuests());

        // Assert.
        panel.ShowsQuests.ShouldBeTrue();
        panel.ShowsMap.ShouldBeFalse();
        panel.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void Panel_InADungeon_ShowsTheMap()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "dungeonMap": true }""");
        using var scope = harness;

        // Act.
        harness.StartOut(InDungeon());

        // Assert.
        panel.ShowsMap.ShouldBeTrue();
        panel.ShowsQuests.ShouldBeFalse();
    }

    [Theory]
    [InlineData(HostKey.F11)]
    [InlineData(HostKey.F12)]
    public void Key_PressedTwice_HidesThenShowsItsPartAndRedraws(HostKey key)
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());
        int redraws = harness.Redraws;

        // Act.
        bool first = harness.Router.PressKey(new HostKeyEvent(key));
        bool hidden = key == SidePanel.MapKey ? !panel.ShowsMap : !panel.ShowsQuests;
        bool second = harness.Router.PressKey(new HostKeyEvent(key));

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        hidden.ShouldBeTrue();
        panel.ShowsMap.ShouldBeTrue();
        panel.ShowsQuests.ShouldBeTrue();
        harness.Redraws.ShouldBe(redraws + 2);
    }

    [Fact]
    public void Keys_BothPartsHidden_TakeNoRoom()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());

        // Act.
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.MapKey));
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.QuestKey));

        // Assert.
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void Key_ItsOptionOff_IsLeftToTheGameAndChangesNothing()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "questLog": true }""");
        using var scope = harness;
        harness.StartOut(InDungeon());
        int redraws = harness.Redraws;

        // Act.
        bool taken = panel.PressKey(new HostKeyEvent(SidePanel.MapKey));

        // Assert.
        taken.ShouldBeFalse();
        panel.MapHidden.ShouldBeFalse();
        harness.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void Key_WithAModifierOrBeforeOut_IsLeftAlone()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;

        // Act.
        bool beforeOut = panel.PressKey(new HostKeyEvent(SidePanel.QuestKey));
        harness.StartOut(InDungeon());
        bool shifted = panel.PressKey(new HostKeyEvent(SidePanel.QuestKey, HostModifiers.Shift));

        // Assert.
        beforeOut.ShouldBeFalse();
        shifted.ShouldBeFalse();
        panel.QuestsHidden.ShouldBeFalse();
    }

    [Fact]
    public void Key_WhileTheOverlayIsOpen_GoesToTheOverlay()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());
        harness.Overlay.Open();

        // Act.
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.MapKey));

        // Assert.
        panel.MapHidden.ShouldBeFalse();
    }

    [Fact]
    public void Layout_FitFullHd_SharesTheWidthAndCentresThePair()
    {
        // Act.
        var (frame, panel) = SidePanelLayout.WithPanel(1920, 1080, FrameScaling.Fit, PixelAspect.Dos43);

        // Assert. The frame gets 640/896 of the width and stays 4:3; the panel is as tall and 256/640 as wide, right beside it.
        frame.ShouldBe(new PixelRect(0, 26, 1371, 1028));
        panel.ShouldBe(new PixelRect(1371, 26, 548, 1028));
    }

    [Fact]
    public void Layout_IntegerFullHd_KeepsWholeScalesForBoth()
    {
        // Act.
        var (frame, panel) = SidePanelLayout.WithPanel(1920, 1080, FrameScaling.Integer, PixelAspect.Dos43);

        // Assert. 4x: the frame is 1280 x 960 and the panel 128 x 4 = 512 wide; the pair (1792) is centred.
        frame.ShouldBe(new PixelRect(64, 60, 1280, 960));
        panel.ShouldBe(new PixelRect(1344, 60, 512, 960));
    }

    [Fact]
    public void Compose_InADungeon_DrawsTheMapWithThePlayerAboveTheQuestTitle()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());

        // Act.
        var composer = Composed(harness, panel);

        // Assert. The 176-pixel grid is centred (x 40) from row 5; the player stands on (1,1); the quest title follows the grid.
        const int originX = 40, originY = 5 * 8;
        Pixel(composer, 2 * 8 + 4, 1 * 8 + 4).ShouldBe(Title);
        Pixel(composer, originX + 16 + 8, originY + 16 + 8).ShouldBe(Player);
        Pixel(composer, originX + 8, originY + 16 + 8).ShouldBe(Wall);
        Pixel(composer, 2 * 8 + 4, (5 + 22 + 1) * 8 + 4).ShouldBe(Title);
    }

    [Fact]
    public void Compose_OnTheOverworldWithNoQuests_PutsTheQuestTitleOnTopAndSaysNone()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));

        // Act.
        var composer = Composed(harness, panel);

        // Assert.
        Pixel(composer, 2 * 8 + 4, 1 * 8 + 4).ShouldBe(Title);
        Pixel(composer, 2 * 8 + 4, 3 * 8 + 4).ShouldBe(Grey);
    }

    [Fact]
    public void QuestLines_ForThePanel_PutOpenQuestsFirstAndFitItsWidth()
    {
        // Arrange.
        var session = WithQuests();

        // Act.
        var lines = OverlayNotebook.OpenFirstQuestLines(session, 28);

        // Assert.
        lines[0].Text.ShouldStartWith(OverlayNotebook.OpenMarker);
        int lastOpen = lines.Select((line, i) => (line, i)).Last(pair => pair.line.Kind == QuestLineKind.OpenHeading).i;
        int firstDone = lines.Select((line, i) => (line, i)).First(pair => pair.line.Kind == QuestLineKind.DoneHeading).i;
        lastOpen.ShouldBeLessThan(firstDone);
        lines.ShouldAllBe(line => line.Text.Length <= 28);
    }
}
