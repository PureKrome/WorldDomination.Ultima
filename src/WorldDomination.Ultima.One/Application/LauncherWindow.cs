using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow : Form, IInputHost, IGameHost
{
    private readonly LauncherSession _session;
    private readonly string _gameDirectory;
    private readonly PlayerSlotStorage _storage;
    private readonly OutAssetReader _outAssets;
    private readonly Label _savePath;
    private readonly ToolTip _savePathTip = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Bitmap _frame = new(LauncherSession.Width, LauncherSession.Height, PixelFormat.Format32bppRgb);
    private readonly FontGlyphSource _glyphs = new();
    private readonly FrameComposer _composer;
    private readonly FrameScene _scene;
    private readonly PcSpeakerQueue _speaker = new();
    private readonly WinFormsSpeakerSink _speakerSink;
    private readonly IHostDialogs _dialogs;
    private readonly InputRouter _input;
    private readonly GameRunner _runner;

    public LauncherWindow(LauncherSession session, string gameDirectory, PlayerSlotStorage storage)
    {
        _session = session;
        _scene = new FrameScene(session);
        _composer = new FrameComposer(_glyphs);
        _input = new InputRouter(this);
        _dialogs = new WinFormsHostDialogs(this);
        _speakerSink = new WinFormsSpeakerSink(_speaker);
        _gameDirectory = gameDirectory;
        _storage = storage;
        Icon = Environment.ProcessPath is { } exe ? Icon.ExtractAssociatedIcon(exe) : null;
        _outAssets = new OutAssetReader(gameDirectory);
        _runner = new GameRunner(session, _scene, TimeProvider.System, this, _input, _speaker, _outAssets.ReadAsset);
        _savePath = new Label
        {
            Text = $"Saves: {storage.ActiveDirectory}",
            Dock = DockStyle.Bottom,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false,
            AutoEllipsis = true
        };
        Controls.Add(_savePath);
        _savePathTip.SetToolTip(_savePath, _savePath.Text);
        Text = "Ultima I";
        ClientSize = new Size(640, 480);
        MinimumSize = new Size(336, 280);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;
        _timer.Tick += (_, _) => _runner.Advance();
        DrawFrame();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Refresh();
        _runner.StartLoading();
        _timer.Start();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        _input.PressKey(ToHostKey(keyData)) || base.ProcessCmdKey(ref msg, keyData);

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (_input.PressText(e.KeyChar, ToHostModifiers(ModifierKeys)))
        {
            e.Handled = true;
        }
    }

    // WinForms only translates: the VK-aligned key code and the modifier bits.
    private static HostKeyEvent ToHostKey(Keys keyData) => new((HostKey)(int)(keyData & Keys.KeyCode), ToHostModifiers(keyData));

    private static HostModifiers ToHostModifiers(Keys keys) =>
        ((keys & Keys.Shift) != 0 ? HostModifiers.Shift : 0)
        | ((keys & Keys.Control) != 0 ? HostModifiers.Control : 0)
        | ((keys & Keys.Alt) != 0 ? HostModifiers.Alt : 0);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        // The original 320x200 pixels fill a 4:3 display.
        int viewportHeight = Math.Max(0, ClientSize.Height - _savePath.Height);
        int width = Math.Min(ClientSize.Width, viewportHeight * 4 / 3);
        int height = width * 3 / 4;
        var destination = new Rectangle((ClientSize.Width - width) / 2, (viewportHeight - height) / 2, width, height);
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(_frame, destination);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();

    }
    void IGameHost.StartGen(GenHandoff handoff)
    {
        _scene.GenText = new GenText(handoff.Adapter);
        _scene.Gen = new GenSession(handoff, _storage);
        UpdateGenTitle(_scene.Gen);
    }

    private void StartOut(GenSession gen, OutHandoff handoff)
    {
        DrawFrame();
        Refresh();
        try
        {
            _scene.Out = OutSession.Start(handoff, _storage, _outAssets.ReadAsset);
            _scene.Out.Notice("Arrow keys to move"); // Host-only start hint; DOS prints no text here.
            _input.ClearOutTypeAhead();
            _runner.RestartOutClock();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            gen.PressKey('\u001b');
            _dialogs.ShowError("Ultima I - OUT load error", $"Could not continue slot {handoff.Slot}.\n\n{ex.Message}");
        }
    }

    private void UpdateGenTitle(GenSession gen)
    {
        Text = gen.Screen switch
        {
            GenScreen.CharacterSelection => $"Ultima I - Character Selection ({gen.Adapter})",
            GenScreen.Creation => $"Ultima I - Character Generation ({gen.Creation.Step}, slot {gen.Creation.Slot})",
            GenScreen.ReplacementSelection or GenScreen.ReplacementConfirmation => "Ultima I - Character Replacement",
            GenScreen.SaveError => "Ultima I - Save Error",
            GenScreen.OutHandoff when gen.Handoff is { } handoff =>
                $"Ultima I - Overworld ({handoff.Adapter}, slot {handoff.Slot})",
            _ => $"Ultima I - GEN ({gen.Adapter})"
        };
    }

    void IGameHost.Redraw() => DrawFrame();

    void IGameHost.Present()
    {
        DrawFrame();
        Update();
    }

    void IGameHost.SetTitle(string title) => Text = title;

    byte[] IGameHost.ReadCastleFile(VideoAdapter adapter) =>
        File.ReadAllBytes(LauncherAssets.CastleFilePath(_gameDirectory, adapter));

    // The sound queues drain with each drawn frame, as they did when the drawing took them.
    private void PlayFrameSounds()
    {
        if (_scene.Gen is null)
        {
            return;
        }

        if (_scene.ShowsSpaceView)
        {
            if (_scene.Space is { } space)
            {
                _speaker.Play(space.TakeSounds());
            }
        }
        else if (_scene.Out is { PendingMondainDeparture: not null })
        {
            if (_scene.Mondain is { } encounter && _scene.MondainAssets is not null)
            {
                _speaker.Play(encounter.TakeSounds());
            }
        }
        else if (_scene.Out is { } overworld)
        {
            _speaker.Play(overworld.TakeSounds());
        }
    }

    private void DrawFrame()
    {
        _runner.PrepareFrame();
        _composer.Compose(_scene);
        PlayFrameSounds();
        var pixels = _composer.Buffer.Pixels;
        var bounds = new Rectangle(0, 0, _frame.Width, _frame.Height);
        var data = _frame.LockBits(bounds, ImageLockMode.WriteOnly, _frame.PixelFormat);
        try
        {
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        }
        finally
        {
            _frame.UnlockBits(data);
        }

        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _frame.Dispose();
            _savePathTip.Dispose();
            _speakerSink.Dispose();
        }
        base.Dispose(disposing);
    }
}
