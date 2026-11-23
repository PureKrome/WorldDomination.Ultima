using System.Drawing;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Application;

// OUT screen furniture: the prompt marker and title caps (a3ea, a48c) and the blinking cursor (c5bc, c655).
internal sealed partial class LauncherWindow
{
    private const int OutCursorTicksPerPhase = 3, OutCursorPhases = 4;

    // The caps and the cursor are drawn over the finished frame, after the text.
    private void DrawOutFurniture(Graphics graphics, ReadOnlySpan<int> palette, OutSession session)
    {
        foreach (var cap in session.Caps)
        {
            DrawOutCap(graphics, palette, cap);
        }

        if (session.CursorCell is var (column, row))
        {
            DrawOutCursor(graphics, palette, session, column, row);
        }
    }

    // a3ea and a48c: character 0x10 or 0x11 in DS:3a72, two lines in DS:3a70 and the edge in DS:3a72.
    private void DrawOutCap(Graphics graphics, ReadOnlySpan<int> palette, OutCap cap)
    {
        bool cga = _gen?.Adapter == VideoAdapter.Cga;
        int frame = palette[cga ? 2 : 1], bright = palette[^1];
        var roles = OutCaps.Pixels(cap.Right);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (roles[y * 8 + x] != OutCapRole.Background)
                {
                    using var brush = new SolidBrush(ToColor(roles[y * 8 + x] == OutCapRole.Frame ? frame : bright));
                    graphics.FillRectangle(brush, cap.Column * 8 + x, cap.Row * 8 + y, 1, 1);
                }
            }
        }
    }

    // c655: 8×8 pixels from the DS:3a24 shape of the current phase, set bits in DS:3a76 and the rest in colour 0.
    private void DrawOutCursor(Graphics graphics, ReadOnlySpan<int> palette, OutSession session, int column, int row)
    {
        bool cga = _gen?.Adapter == VideoAdapter.Cga;
        using var ink = new SolidBrush(ToColor(palette[cga ? 3 : 0xb]));
        using var paper = new SolidBrush(ToColor(palette[0]));
        var shape = session.CursorRows(_outCursorPhase);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                graphics.FillRectangle((shape[y] >> x & 1) != 0 ? ink : paper, column * 8 + x, row * 8 + y, 1, 1);
            }
        }
    }
}
