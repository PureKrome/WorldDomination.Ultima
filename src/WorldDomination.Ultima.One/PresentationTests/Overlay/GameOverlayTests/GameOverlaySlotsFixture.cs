using System.Text;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

internal static class GameOverlaySlotsFixture
{
    internal const int PanelFill = 0x0000aa, Title = 0xffff55, Text = 0xffffff, Grey = 0x8c8cb4, Note = 0xaaaaaa, Bad = 0xff5555, Bar = 0x5555ff;

    internal static HostKeyEvent K(HostKey key) => new(key);

    internal static byte[] Record(string name, int hitPoints = 100)
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x16), (short)hitPoints);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x28), 50);
        return bytes;
    }

    internal static (OverlayHarness Harness, string Saves) WithSlots()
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

    internal static int RowsOf(FrameComposer composer, OverlayHarness harness)
    {
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        composer.ComposeOverlay(harness.Overlay);
        int rows = Rows(composer.Overlay).Count;
        harness.Overlay.Close();
        return rows;
    }

    // The panel rows only: for each text row that has any non-panel pixel, the colours at cells 0 and 1 of the inner area.
    internal static List<int[]> Rows(OverlayBuffer buffer)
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
