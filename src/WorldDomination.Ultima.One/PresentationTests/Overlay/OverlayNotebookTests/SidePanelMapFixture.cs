namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests;

internal static class SidePanelMapFixture
{
    internal const string Descriptor = """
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

    internal const string BothOn = """{ "dungeonMap": true, "questLog": true }""";

    internal const int PanelFill = 0x0000aa, Title = 0xffff55, Good = 0x55ff55;

    internal const int Wall = 0xaaaaaa, Floor = 0x000066, Door = 0xaa5500, Ladder = 0x55ff55, Player = 0xffff55;

    // The side panel's map grid: 11 cells of 16 pixels, centred in the 256-pixel panel, from text row 5.
    internal const int OriginX = (SidePanelBuffer.Width - 11 * 16) / 2, OriginY = 5 * 8;

    // The side panel's text: two columns in, 28 columns wide; the quest lines start two rows under the quest title.
    internal const int TextLeft = 2, TextColumns = SidePanelBuffer.Columns - 4;

    internal static HostKeyEvent K(HostKey key) => new(key);

    internal static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null, bool slots = false)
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

    internal static OutSession InDungeon()
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        return session;
    }

    internal static OutSession WithQuests()
    {
        byte[] record = SyntheticScenes.Record(39, 39);
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 0xffff); // Lord British's castle: in progress.
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 1); // The Black Dragon's castle: done.
        return SyntheticScenes.Out(record);
    }

    internal static FrameComposer Composed(OverlayHarness harness, SidePanel panel)
    {
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        composer.ComposeSidePanel(panel);
        return composer;
    }

    internal static int Pixel(FrameComposer composer, int x, int y) => composer.Panel.Pixels[y * SidePanelBuffer.Width + x];
}
