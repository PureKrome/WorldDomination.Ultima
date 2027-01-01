using System.Text;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

internal static class SidePanelStatsFixture
{
    internal const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "questLog", "label": "Quest log", "kind": "bool", "scope": "live", "default": false },
            { "id": "turnCount", "label": "Turn count", "kind": "bool", "scope": "live", "default": false },
            { "id": "coordinates", "label": "Coordinates", "kind": "bool", "scope": "live", "default": false }
          ]
        }
        """;

    internal const string BothOn = """{ "turnCount": true, "coordinates": true }""";

    internal const int Text = 0xffffff, Fill = 0x0000aa;

    internal const int Footer = SidePanelBuffer.Rows - 2;

    internal static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null)
    {
        var harness = new OverlayHarness(Descriptor, settings);
        var panel = new SidePanel(harness.Overlay);
        harness.Router.Panel = panel;
        return (harness, panel);
    }

    internal static OutSession Overworld(uint turns = 1234)
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xac), turns);
        return SyntheticScenes.Out(record);
    }

    internal static OutSession InDungeon()
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        return session;
    }

    internal static string Drawn(OverlayHarness harness, SidePanel panel)
    {
        var glyphs = new RecordingGlyphs();
        var composer = new FrameComposer(glyphs);
        composer.Compose(harness.Scene);
        glyphs.Text.Clear();
        composer.ComposeSidePanel(panel);
        return glyphs.Text.ToString().Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    internal static int Pixel(FrameComposer composer, int x, int y) => composer.Panel.Pixels[y * SidePanelBuffer.Width + x];

    /// <summary>A glyph source that records each character it is asked for, so a test can read what was drawn.</summary>
    internal sealed class RecordingGlyphs : IGlyphSource
    {
        public StringBuilder Text { get; } = new();

        public ReadOnlySpan<byte> GetMask(char character, out int top)
        {
            _ = Text.Append(character);
            top = 0;
            return [];
        }
    }
}
