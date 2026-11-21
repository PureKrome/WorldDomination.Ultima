using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Application;

internal sealed class LauncherWindow : Form
{
    private readonly LauncherSession _session;
    private readonly string _gameDirectory;
    private readonly Stopwatch _clock = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Bitmap _frame = new(LauncherSession.Width, LauncherSession.Height, PixelFormat.Format32bppRgb);
    private readonly int[] _rgb = new int[LauncherSession.Width * LauncherSession.Height];
    private readonly Font _font = new("Consolas", 10, GraphicsUnit.Pixel);
    private readonly StringFormat _glyphFormat = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
    };
    private long _processedTicks;
    private GenSession? _gen;
    private GenText? _genText;

    public LauncherWindow(LauncherSession session, string gameDirectory)
    {
        _session = session;
        _gameDirectory = gameDirectory;
        Text = "Ultima I";
        ClientSize = new Size(640, 480);
        MinimumSize = new Size(336, 280);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        DoubleBuffered = true;
        _timer.Tick += Advance;
        DrawFrame();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Refresh();
        _timer.Start();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.F4))
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (_gen is not { } gen)
        {
            _session.PressKey();
        }
        else if (gen.PressKey(ToGenKey(keyData)))
        {
            UpdateGenTitle(gen);
            DrawFrame();
        }
        return true;
    }

    private static char ToGenKey(Keys keyData) => keyData switch
    {
        Keys.A or (Keys.Shift | Keys.A) => 'a',
        Keys.B or (Keys.Shift | Keys.B) => 'b',
        Keys.Enter => '\r',
        Keys.Escape => '\u001b',
        >= Keys.D1 and <= Keys.D4 => (char)keyData,
        >= Keys.NumPad1 and <= Keys.NumPad4 => (char)('1' + (keyData - Keys.NumPad1)),
        _ => '\0'
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        // The original 320x200 pixels fill a 4:3 display.
        int width = Math.Min(ClientSize.Width, ClientSize.Height * 4 / 3);
        int height = width * 3 / 4;
        var destination = new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(_frame, destination);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    private void Advance(object? sender, EventArgs e)
    {
        if (_session.Phase == LauncherPhase.Loading)
        {
            _session.Start(File.ReadAllBytes(Path.Combine(_gameDirectory, LauncherAssets.CastleFileName(_session.Adapter))));
            _clock.Start();
            DrawFrame();
            return;
        }

        long tick = (long)(_clock.Elapsed.TotalSeconds * LauncherSession.TicksPerSecond);
        bool redraw = false;
        while (_processedTicks < tick)
        {
            _processedTicks++;
            redraw |= _session.Tick();
            if (_session.Handoff is { } handoff)
            {
                StartGen(handoff);
                DrawFrame();
                return;
            }
        }

        if (redraw)
        {
            DrawFrame();
        }
    }

    private void StartGen(GenHandoff handoff)
    {
        _timer.Stop();
        _genText = new GenText(File.ReadAllBytes(Path.Combine(_gameDirectory, "GEN.EXE")), handoff.Adapter);
        _gen = new GenSession(handoff, new SaveDirectory(_gameDirectory).ReadSlot);
        UpdateGenTitle(_gen);
    }

    private void UpdateGenTitle(GenSession gen)
    {
        Text = gen.Screen switch
        {
            GenScreen.CharacterSelection => $"Ultima I - Character Selection ({gen.Adapter})",
            GenScreen.CreationUnavailable => "Ultima I - Character creation not yet ported",
            GenScreen.OutPlaceholder when gen.Handoff is { } handoff =>
                $"Ultima I - OUT not yet ported ({handoff.Adapter}, slot {handoff.Slot})",
            _ => $"Ultima I - GEN ({gen.Adapter})"
        };
    }

    private void DrawFrame()
    {
        var indices = _session.Pixels;
        var palette = _session.Palette;
        if (_gen is null)
        {
            for (int i = 0; i < indices.Length; i++)
            {
                _rgb[i] = palette[indices[i]];
            }
        }
        else
        {
            Array.Fill(_rgb, palette[0]);
        }

        var bounds = new Rectangle(0, 0, _frame.Width, _frame.Height);
        var data = _frame.LockBits(bounds, ImageLockMode.WriteOnly, _frame.PixelFormat);
        try
        {
            Marshal.Copy(_rgb, 0, data.Scan0, _rgb.Length);
        }
        finally
        {
            _frame.UnlockBits(data);
        }

        using var graphics = Graphics.FromImage(_frame);
        graphics.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
        if (_gen is { } gen && _genText is { } genText)
        {
            using var border = new SolidBrush(ToColor(palette[gen.Adapter == VideoAdapter.Cga ? 2 : 1]));
            using var edge = new Pen(ToColor(palette[^1]));
            graphics.FillRectangle(border, 0, 0, 320, 7);
            graphics.FillRectangle(border, 0, 7, 7, 186);
            graphics.FillRectangle(border, 313, 7, 7, 186);
            graphics.FillRectangle(border, 0, 193, 320, 7);
            graphics.DrawRectangle(edge, 7, 7, 305, 185);
            if (gen.Screen == GenScreen.CharacterSelection)
            {
                graphics.FillRectangle(border, 72, 7, 184, 1);
            }

            foreach (var line in genText.Lines(gen))
            {
                DrawText(graphics, line, palette[line.Color]);
            }
        }
        else
        {
            foreach (var line in _session.Text)
            {
                DrawText(graphics, line, palette[line.Color]);
            }
        }

        Invalidate();
    }

    private void DrawText(Graphics graphics, ScreenText line, int rgb)
    {
        using var brush = new SolidBrush(ToColor(rgb));
        for (int i = 0; i < line.Value.Length; i++)
        {
            if (line.Value[i] == ' ')
            {
                continue;
            }

            var cell = new RectangleF((line.Column + i) * 8, line.Row * 8, 8, 8);
            graphics.DrawString(line.Value[i].ToString(), _font, brush, cell, _glyphFormat);
        }
    }

    private static Color ToColor(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _frame.Dispose();
            _font.Dispose();
            _glyphFormat.Dispose();
        }
        base.Dispose(disposing);
    }
}
