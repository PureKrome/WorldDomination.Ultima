namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

internal static class SidePanelFixture
{
    internal const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "dungeonMap", "label": "Dungeon map", "kind": "bool", "scope": "live", "default": false },
            { "id": "questLog", "label": "Quest log", "kind": "bool", "scope": "live", "default": false }
          ]
        }
        """;

    internal const string BothOn = """{ "dungeonMap": true, "questLog": true }""";

    internal const int Title = 0xffff55, Grey = 0x8c8cb4, Wall = 0xaaaaaa, Player = 0xffff55;

    internal static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null)
    {
        var harness = new OverlayHarness(Descriptor, settings);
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
        SyntheticScenes.Word(record, 0x3a + 2 * 1, 1); // Lord British's castle: done.
        SyntheticScenes.Word(record, 0x3a + 2 * 6, 0xffff); // The Black Dragon's castle: in progress.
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
