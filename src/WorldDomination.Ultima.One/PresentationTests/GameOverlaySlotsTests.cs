using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The "Save slots" overlay page (#163): reachable from the options with Tab, read-only, drawn from the Domain text.</summary>
public sealed class GameOverlaySlotsTests
{
    private const int PanelFill = 0x0000aa, Title = 0xffff55, Text = 0xffffff, Grey = 0x8c8cb4, Note = 0xaaaaaa, Bad = 0xff5555, Bar = 0x5555ff;

    private static HostKeyEvent K(HostKey key) => new(key);

    private static byte[] Record(string name, int hitPoints = 100)
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x16), (short)hitPoints);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x28), 50);
        return bytes;
    }

    private static (OverlayHarness Harness, string Saves) WithSlots()
    {
        var harness = new OverlayHarness();
        string saves = Path.Combine(harness.Scratch.FullName, "saves");
        string install = Path.Combine(harness.Scratch.FullName, "install");
        Directory.CreateDirectory(saves);
        Directory.CreateDirectory(install);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER1.U1"), Record("Avatar"));
        File.WriteAllBytes(Path.Combine(saves, "PLAYER3.U1"), new byte[5]);
        harness.Overlay.Slots = new PlayerSlotStorage(saves, install);
        return (harness, saves);
    }

    [Fact]
    public void Tab_WithoutSlotsDoesNothing()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Assert.
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Theory]
    [InlineData(HostKey.Tab)]
    [InlineData(HostKey.PageDown)]
    [InlineData(HostKey.PageUp)]
    public void PageKeys_SwitchToTheSlotsPageAndBack_ReadingTheSlotsEachTime(HostKey key)
    {
        // Arrange.
        var (harness, saves) = WithSlots();
        using var _ = harness;
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(K(key));
        var first = harness.Overlay.SlotSummaries.Select(summary => summary.State).ToList();
        File.WriteAllBytes(Path.Combine(saves, "PLAYER2.U1"), Record("Second"));
        harness.Overlay.PressKey(K(key));
        var pageAfterBack = harness.Overlay.Page;
        harness.Overlay.PressKey(K(key));

        // Assert.
        first.ShouldBe([SlotState.Usable, SlotState.Empty, SlotState.Unusable, SlotState.Empty]);
        pageAfterBack.ShouldBe(OverlayPage.Options);
        harness.Overlay.Page.ShouldBe(OverlayPage.SaveSlots);
        harness.Overlay.SlotSummaries[1].State.ShouldBe(SlotState.Usable);
        harness.Overlay.Version.ShouldBeGreaterThan(version);
    }

    [Fact]
    public void SlotsPage_UpDownAndDigitsSelect_OtherKeysAreIgnoredAndEscapeCloses()
    {
        // Arrange.
        var (harness, _) = WithSlots();
        using var _1 = harness;
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(K(HostKey.Up));
        int wrapped = harness.Overlay.SelectedSlot;
        harness.Overlay.PressKey(K(HostKey.Down));
        int back = harness.Overlay.SelectedSlot;
        harness.Overlay.PressKey(K(HostKey.D3));
        int digit = harness.Overlay.SelectedSlot;
        int version = harness.Overlay.Version;
        harness.Overlay.PressKey(K(HostKey.Left));
        harness.Overlay.PressKey(K(HostKey.Enter));
        harness.Overlay.PressKey(K(HostKey.D5));
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        wrapped.ShouldBe(4);
        back.ShouldBe(1);
        digit.ShouldBe(3);
        harness.Overlay.Version.ShouldBeGreaterThan(version); // Closing bumps it; the ignored keys did not change the selection.
        harness.Overlay.SelectedSlot.ShouldBe(3);
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void Reopening_StartsOnTheOptionsPage()
    {
        // Arrange.
        var (harness, _) = WithSlots();
        using var _1 = harness;
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Overlay.Close();

        // Act.
        harness.Overlay.Open();

        // Assert.
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void BrowsingTheSlotsPage_WritesNothing()
    {
        // Arrange.
        var (harness, saves) = WithSlots();
        using var _1 = harness;
        string slot = Path.Combine(saves, "PLAYER1.U1");
        var stamp = new DateTime(2021, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(slot, stamp);
        byte[] bytes = File.ReadAllBytes(slot);
        var listing = Directory.GetFileSystemEntries(saves);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Overlay.PressKey(K(HostKey.Down));
        composer.ComposeOverlay(harness.Overlay);
        harness.Overlay.Close();

        // Assert.
        File.ReadAllBytes(slot).ShouldBe(bytes);
        File.GetLastWriteTimeUtc(slot).ShouldBe(stamp);
        Directory.GetFileSystemEntries(saves).ShouldBe(listing);
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void Compose_OptionsPageHintsAtTheSlotsPageOnlyWhenThereAreSlots()
    {
        // Arrange.
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        using var plain = new OverlayHarness();
        var (withSlots, _) = WithSlots();
        using var _1 = withSlots;

        // Act.
        int plainRows = RowsOf(composer, plain);
        int slotRows = RowsOf(composer, withSlots);

        // Assert.
        slotRows.ShouldBe(plainRows + 1);
    }

    [Fact]
    public void Compose_SlotsPage_ShowsTheListWithTheSelectionBarAndColouredStates()
    {
        // Arrange.
        var (harness, _) = WithSlots();
        using var _1 = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        var colours = Rows(composer.Overlay);

        // Assert. Title row, blank, then slots 1 (selected usable), 2 (empty, grey), 3 (unusable, red) and 4 (empty).
        int top = colours.FindIndex(row => row[1] == Title);
        top.ShouldBeGreaterThan(0);
        colours[top + 2][0].ShouldBe(Bar);
        colours[top + 2][1].ShouldBe(Title);
        colours[top + 3][1].ShouldBe(Grey);
        colours[top + 4][1].ShouldBe(Bad);
        colours[top + 5][1].ShouldBe(Grey);
        colours[top + 7][1].ShouldBe(Text); // "Player: Avatar".
        colours.Any(row => row[1] == Note).ShouldBeTrue();
    }

    [Fact]
    public void Compose_SlotsPage_AnUnusableSelectionShowsItsProblemAndAnEmptyOneShowsNoDetail()
    {
        // Arrange.
        var (harness, _) = WithSlots();
        using var _1 = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Overlay.PressKey(K(HostKey.D3));
        composer.ComposeOverlay(harness.Overlay);
        int unusableRows = Rows(composer.Overlay).Count;
        harness.Overlay.PressKey(K(HostKey.D2));
        composer.ComposeOverlay(harness.Overlay);

        // Act.
        int emptyRows = Rows(composer.Overlay).Count;

        // Assert.
        unusableRows.ShouldBeGreaterThan(emptyRows);
    }

    private static int RowsOf(FrameComposer composer, OverlayHarness harness)
    {
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        composer.ComposeOverlay(harness.Overlay);
        int rows = Rows(composer.Overlay).Count;
        harness.Overlay.Close();
        return rows;
    }

    // The panel rows only: for each text row that has any non-panel pixel, the colours at cells 0 and 1 of the inner area.
    private static List<int[]> Rows(OverlayBuffer buffer)
    {
        int At(int x, int y) => buffer.Pixels[y * OverlayBuffer.Width + x];
        var rows = new List<int[]>();
        for (int cy = 0; cy < OverlayBuffer.Rows; cy++)
        {
            int panel = At(8 * 8 + 4, cy * 8 + 4);
            if (panel != PanelFill)
            {
                continue;
            }

            int inner = 10 * 8;
            rows.Add([At(inner - 3, cy * 8 + 1), At(inner + 4, cy * 8 + 4)]);
        }

        return rows;
    }
}
