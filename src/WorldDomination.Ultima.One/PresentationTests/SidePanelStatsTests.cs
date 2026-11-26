using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The side panel's turn counter and overworld coordinates lines: when each shows and what it says.</summary>
public sealed class SidePanelStatsTests
{
    private const string Descriptor = """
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

    private const string BothOn = """{ "turnCount": true, "coordinates": true }""";
    private const int Text = 0xffffff, Fill = 0x0000aa;
    private const int Footer = SidePanelBuffer.Rows - 2;

    private static (OverlayHarness Harness, SidePanel Panel) Panel(string? settings = null)
    {
        var harness = new OverlayHarness(Descriptor, settings);
        var panel = new SidePanel(harness.Overlay);
        harness.Router.Panel = panel;
        return (harness, panel);
    }

    private static OutSession Overworld(uint turns = 1234)
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xac), turns);
        return SyntheticScenes.Out(record);
    }

    private static OutSession InDungeon()
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        return session;
    }

    private static string Drawn(OverlayHarness harness, SidePanel panel)
    {
        var glyphs = new RecordingGlyphs();
        var composer = new FrameComposer(glyphs);
        composer.Compose(harness.Scene);
        glyphs.Text.Clear();
        composer.ComposeSidePanel(panel);
        return glyphs.Text.ToString().Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    private static int Pixel(FrameComposer composer, int x, int y) => composer.Panel.Pixels[y * SidePanelBuffer.Width + x];

    [Fact]
    public void Panel_OptionsOff_ShowsNeitherLine()
    {
        // Arrange.
        var (harness, panel) = Panel();
        using var scope = harness;

        // Act.
        harness.StartOut(Overworld());

        // Assert.
        panel.ShowsTurns.ShouldBeFalse();
        panel.ShowsCoordinates.ShouldBeFalse();
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void Panel_OptionsOnBeforeOut_IsNotVisible()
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
    public void Panel_OnTheOverworld_ShowsTheTurnCounterAndThePosition()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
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
    public void Panel_InADungeon_ShowsTheTurnCounterButNotThePosition()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());

        // Act.
        string drawn = Drawn(harness, panel);

        // Assert.
        panel.ShowsTurns.ShouldBeTrue();
        panel.ShowsCoordinates.ShouldBeFalse();
        drawn.ShouldContain("Turns:");
        drawn.ShouldNotContain("X:");
    }

    [Fact]
    public void Panel_OnlyCoordinatesOn_ShowsThePositionAlone()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "coordinates": true }""");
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
    public void Compose_BothLines_SitAboveABlankRowOverTheFooter()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(Overworld());
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeSidePanel(panel);

        // Assert.
        Pixel(composer, 2 * 8 + 4, (Footer - 3) * 8 + 4).ShouldBe(Text);
        Pixel(composer, 2 * 8 + 4, (Footer - 2) * 8 + 4).ShouldBe(Text);
        Pixel(composer, 2 * 8 + 4, (Footer - 1) * 8 + 4).ShouldBe(Fill);
    }

    [Fact]
    public void Compose_WithTheQuestLog_LeavesABlankRowAboveTheLines()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "questLog": true, "turnCount": true, "coordinates": true }""");
        using var scope = harness;
        harness.StartOut(Overworld());
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeSidePanel(panel);

        // Assert.
        panel.ShowsQuests.ShouldBeTrue();
        Pixel(composer, 2 * 8 + 4, (Footer - 4) * 8 + 4).ShouldBe(Fill);
        Pixel(composer, 2 * 8 + 4, (Footer - 3) * 8 + 4).ShouldBe(Text);
    }

    [Fact]
    public void Overlay_TurningAnOptionOn_ShowsItsLineAtOnce()
    {
        // Arrange.
        var (harness, panel) = Panel();
        using var scope = harness;
        harness.StartOut(Overworld());
        bool before = panel.ShowsTurns;

        // Act.
        harness.Overlay.Open();
        _ = harness.Overlay.PressKey(new HostKeyEvent(HostKey.Down)); // Turn count (the quest log is the first line).
        _ = harness.Overlay.PressKey(new HostKeyEvent(HostKey.Right));

        // Assert.
        before.ShouldBeFalse();
        panel.ShowsTurns.ShouldBeTrue();
        (harness.SettingsFileText ?? string.Empty).ShouldContain("turnCount");
    }

    /// <summary>A glyph source that records each character it is asked for, so a test can read what was drawn.</summary>
    private sealed class RecordingGlyphs : IGlyphSource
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
