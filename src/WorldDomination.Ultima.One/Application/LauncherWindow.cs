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

internal sealed partial class LauncherWindow : Form, IInputHost
{
    // Nominal PC PIT clock and BIOS divisor. OUT counts timer callbacks, not seconds per turn.
    private const long PitFrequency = 1_193_182, BiosDivisor = 65_536;
    private readonly LauncherSession _session;
    private readonly string _gameDirectory;
    private readonly PlayerSlotStorage _storage;
    private readonly OutAssetReader _outAssets;
    private readonly Label _savePath;
    private readonly ToolTip _savePathTip = new();
    private static readonly TimeSpan MinimumLoadingTime = TimeSpan.FromSeconds(3);
    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _loadingClock = new();
    private bool _loadingSkipped;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Bitmap _frame = new(LauncherSession.Width, LauncherSession.Height, PixelFormat.Format32bppRgb);
    private readonly FontGlyphSource _glyphs = new();
    private readonly FrameComposer _composer;
    private readonly FrameScene _scene;
    private long _processedTicks;
    private long _outClockStart;
    private long _processedOutTicks;
    private int _outCursorPhase;
    private GenSession? _gen;
    private GenText? _genText;
    private OutSession? _out;
    private readonly PcSpeakerPlayer _speaker = new();
    private readonly InputRouter _input;

    public LauncherWindow(LauncherSession session, string gameDirectory, PlayerSlotStorage storage)
    {
        _session = session;
        _scene = new FrameScene(session);
        _composer = new FrameComposer(_glyphs);
        _input = new InputRouter(this);
        _gameDirectory = gameDirectory;
        _storage = storage;
        Icon = Environment.ProcessPath is { } exe ? Icon.ExtractAssociatedIcon(exe) : null;
        _outAssets = new OutAssetReader(gameDirectory);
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
        _timer.Tick += Advance;
        DrawFrame();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Refresh();
        _loadingClock.Start();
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

    private void Advance(object? sender, EventArgs e)
    {
        if (_out is { } outSession)
        {
            if (outSession.PendingSpaceDeparture is { } departure)
            {
                AdvanceSpace(outSession, departure);
            }
            else if (outSession.PendingMondainDeparture is { } finale)
            {
                AdvanceMondain(outSession, finale);
            }
            else
            {
                AdvanceOut(outSession);
            }

            return;
        }

        if (_session.Phase == LauncherPhase.Loading)
        {
            // Port-only: keep the loading screen visible for a minimum time; any key skips the wait.
            if (!_loadingSkipped && _loadingClock.Elapsed < MinimumLoadingTime)
            {
                return;
            }

            _loadingClock.Stop();
            _session.Start(File.ReadAllBytes(LauncherAssets.CastleFilePath(_gameDirectory, _session.Adapter)));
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

    private void AdvanceOut(OutSession session)
    {
        long ticks = (long)((Int128)Stopwatch.GetElapsedTime(_outClockStart).Ticks * PitFrequency
            / (TimeSpan.TicksPerSecond * BiosDivisor));
        bool redraw = false;
        while (_processedOutTicks < ticks)
        {
            _processedOutTicks++;
            redraw |= session.AdvanceDosTimerTick();
            _input.DrainOutTypeAhead(session);
        }

        // c655: the cursor shape changes every three timer ticks (the delay of the b97f and a81d polls).
        int phase = (int)(_processedOutTicks / OutCursorTicksPerPhase % OutCursorPhases);
        if (phase != _outCursorPhase)
        {
            _outCursorPhase = phase;
            redraw |= session.CursorCell is not null;
        }

        if (redraw)
        {
            DrawFrame();
        }
    }

    private void StartGen(GenHandoff handoff)
    {
        _timer.Stop();
        _genText = new GenText(handoff.Adapter);
        _gen = new GenSession(handoff, _storage);
        UpdateGenTitle(_gen);
    }

    private void StartOut(GenSession gen, OutHandoff handoff)
    {
        DrawFrame();
        Refresh();
        try
        {
            _out = OutSession.Start(handoff, _storage, _outAssets.ReadAsset);
            _out.Notice("Arrow keys to move"); // Host-only start hint; DOS prints no text here.
            _input.ClearOutTypeAhead();
            _outClockStart = Stopwatch.GetTimestamp();
            _processedOutTicks = 0;
            _timer.Start();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            gen.PressKey('\u001b');
            MessageBox.Show(this, $"Could not continue slot {handoff.Slot}.\n\n{ex.Message}",
                "Ultima I - OUT load error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

    // Copies the host-held state that the composer reads. The sessions are shared, not copied.
    private void SyncScene()
    {
        _scene.Gen = _gen;
        _scene.GenText = _genText;
        _scene.Out = _out;
        _scene.OutCursorPhase = _outCursorPhase;
        _scene.Space = _space;
        _scene.SpaceLoadError = _spaceLoadError;
        _scene.SpaceLiftOff = _spaceLiftOff;
        _scene.Mondain = _mondain;
        _scene.MondainAssets = _mondainAssets;
        _scene.MondainLoadError = _mondainLoadError;
        _scene.MondainAdapter = _mondainAdapter;
        _scene.MondainPrompt = _input.MondainPrompt switch
        {
            HostKey.A => MondainPromptKind.Attack,
            HostKey.C => MondainPromptKind.Cast,
            HostKey.R => MondainPromptKind.Ready,
            _ => MondainPromptKind.None
        };
        _scene.MondainEquipment = _input.MondainEquipment;
        _scene.MondainIntro = _mondainIntro;
        _scene.MondainStats = _input.MondainStats;
        _scene.MondainStatsPage = _input.MondainStatsPage;
        _scene.MondainFlashing = MondainFlashing;
        _scene.MondainCursorPhase = _mondainCursorPhase;
    }

    // The sound queues drain with each drawn frame, as they did when the drawing took them.
    private void PlayFrameSounds()
    {
        if (_gen is null)
        {
            return;
        }

        if (_scene.ShowsSpaceView)
        {
            if (_space is { } space)
            {
                _speaker.Play(space.TakeSounds());
            }
        }
        else if (_out is { PendingMondainDeparture: not null })
        {
            if (_mondain is { } encounter && _mondainAssets is not null)
            {
                _speaker.Play(encounter.TakeSounds());
            }
        }
        else if (_out is { } overworld)
        {
            _speaker.Play(overworld.TakeSounds());
        }
    }

    private void DrawFrame()
    {
        SyncScene();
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
            _speaker.Dispose();
        }
        base.Dispose(disposing);
    }
}
