using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// The MonoGame host. Every update advances the game clocks; every draw puts the composed 320 x 200 frame on screen at 4:3
/// (see <see cref="FrameLayout"/>) with the save path in a strip below it. It owns no rules: the Presentation layer
/// composes, routes input and times the game, and this class only translates between it and MonoGame.
/// </summary>
internal sealed partial class UltimaGame : Game, IInputHost, IGameHost
{
    private readonly LauncherSession _session;
    private readonly string _gameDirectory;
    private readonly PlayerSlotStorage _storage;
    private readonly OutAssetReader _outAssets;
    private readonly string _savePathText;
    private readonly GraphicsDeviceManager _graphics;
    private readonly ConsolasGlyphSource _glyphs = new();
    private readonly FrameComposer _composer;
    private readonly FrameScene _scene;
    private readonly PcSpeakerQueue _speaker = new();
    private readonly IHostDialogs _dialogs;
    private readonly InputRouter _input;
    private readonly GameRunner _runner;
    private readonly int[] _upload = new int[PixelBuffer.Width * PixelBuffer.Height];
    private readonly int[] _overlayUpload = new int[OverlayBuffer.Width * OverlayBuffer.Height];
    private readonly GameOverlay _overlay;
    private readonly SidePanel _panel;
    private readonly int[] _panelUpload = new int[SidePanelBuffer.Width * SidePanelBuffer.Height];
    private readonly DisplayAudioOptions _display;
    private MonoGameSpeakerSink? _speakerSink;
    private SpriteBatch? _batch;
    private Texture2D? _frame, _strip, _overlayFrame, _panelFrame;
    private bool _panelShown;
    private int _overlayShownVersion = -1;
    private readonly OverlayKeyMapper _overlayKeys = new();
    private int _stripWidth;
    private bool _suppressText;
    private bool _applyingWindow;

    public UltimaGame(LauncherSession session, string gameDirectory, PlayerSlotStorage storage, OverlaySetup setup)
    {
        _session = session;
        _scene = new FrameScene(session);
        _composer = new FrameComposer(_glyphs);
        _input = new InputRouter(this);
        _dialogs = new SdlHostDialogs(() => Window.Handle);
        _gameDirectory = gameDirectory;
        _storage = storage;
        _savePathText = $"Saves: {storage.ActiveDirectory}";
        _outAssets = new OutAssetReader(gameDirectory);
        _runner = new GameRunner(session, _scene, TimeProvider.System, this, _input, _speaker, _outAssets.ReadAsset);
        _display = setup.DisplayAudio();
        _overlay = CreateOverlay(setup);
        _overlay.Slots = storage;
        _overlay.Scene = _scene;
        _input.Overlay = _overlay;
        _panel = new SidePanel(_overlay);
        _input.Panel = _panel;
        _graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = _display.Fullscreen,
            HardwareModeSwitch = false, // Borderless full screen: no display mode change.
            PreferredBackBufferWidth = _display.Fullscreen ? DesktopWidth : _display.WindowWidth,
            PreferredBackBufferHeight = _display.Fullscreen ? DesktopHeight : _display.WindowHeight,
            SynchronizeWithVerticalRetrace = true
        };
        Window.Title = "Ultima I";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => Resized();
        Window.KeyDown += OnKeyDown;
        Window.TextInput += OnTextInput;
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromMilliseconds(15);
        InactiveSleepTime = TimeSpan.Zero; // The game keeps its clocks when the window is behind another.
    }

    protected override void Initialize()
    {
        base.Initialize();
        SdlNative.SetMinimumWindowSize(Window.Handle, FrameLayout.MinimumWidth, FrameLayout.MinimumHeight);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _batch = new SpriteBatch(GraphicsDevice);
        _frame = new Texture2D(GraphicsDevice, PixelBuffer.Width, PixelBuffer.Height, false, SurfaceFormat.Color);
        _overlayFrame = new Texture2D(GraphicsDevice, OverlayBuffer.Width, OverlayBuffer.Height, false, SurfaceFormat.Color);
        _panelFrame = new Texture2D(GraphicsDevice, SidePanelBuffer.Width, SidePanelBuffer.Height, false, SurfaceFormat.Color);
        _speakerSink = new MonoGameSpeakerSink(_speaker, _display); // Created at load: the audio device takes about a second to start.
        DrawFrame();
        _runner.StartLoading();
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        PollOverlayKey();
        _runner.Advance();
        _speakerSink?.Feed();
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        RenderToScreen();
    }

    private static int DesktopWidth => GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;

    private static int DesktopHeight => GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;

    // Window size and full screen apply through the GraphicsDeviceManager: full screen is borderless at the desktop size, and leaving it returns to the chosen window size.
    private void ApplyWindow()
    {
        _applyingWindow = true; // ApplyChanges raises ClientSizeChanged, possibly with intermediate bounds; those are not the user resizing.
        try
        {
            _graphics.IsFullScreen = _display.Fullscreen;
            _graphics.PreferredBackBufferWidth = _display.Fullscreen ? DesktopWidth : _display.WindowWidth;
            _graphics.PreferredBackBufferHeight = _display.Fullscreen ? DesktopHeight : _display.WindowHeight;
            _graphics.ApplyChanges();
        }
        finally
        {
            _applyingWindow = false;
        }
    }

    private void Resized()
    {
        if (_applyingWindow)
        {
            return;
        }

        var bounds = Window.ClientBounds;
        if (bounds.Width > 0 && bounds.Height > 0
            && (bounds.Width != _graphics.PreferredBackBufferWidth || bounds.Height != _graphics.PreferredBackBufferHeight))
        {
            _graphics.PreferredBackBufferWidth = bounds.Width;
            _graphics.PreferredBackBufferHeight = bounds.Height;
            _graphics.ApplyChanges();
        }
    }

    // Letterboxed, nearest-neighbour (PointClamp), as the WinForms host drew it; see FrameLayout for the rule.
    private void RenderToScreen()
    {
        if (_batch is null || _frame is null)
        {
            return;
        }

        int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        GraphicsDevice.Clear(Color.Black);
        // The side panel, when it was drawn with the last frame, takes room to the frame's right and the pair is centred.
        var (frame, panel) = _panelShown ? _display.FrameWithPanel(width, height) : (_display.Frame(width, height), default);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_overlay.IsOpen && _overlayFrame is not null ? OverlayTexture(_overlayFrame) : _frame, new Rectangle(frame.X, frame.Y, frame.Width, frame.Height), Color.White);
        if (_panelShown && _panelFrame is not null)
        {
            _batch.Draw(_panelFrame, new Rectangle(panel.X, panel.Y, panel.Width, panel.Height), Color.White);
        }

        var strip = FrameLayout.Strip(width, height);
        if (strip.Width > 0 && strip.Height == FrameLayout.StripHeight)
        {
            _batch.Draw(StripTexture(strip.Width), new Rectangle(strip.X, strip.Y, strip.Width, strip.Height), Color.White);
        }

        _batch.End();
    }

    // The overlay is a 640 x 400 buffer of the dimmed frame and the panel; it is the same 4:3 shape, so the frame rectangle scales it.
    private Texture2D OverlayTexture(Texture2D texture)
    {
        if (_overlayShownVersion != _overlay.Version)
        {
            _composer.ComposeOverlay(_overlay);
            FrameUpload.ToRgba(_composer.Overlay.Pixels, _overlayUpload);
            texture.SetData(_overlayUpload);
            _overlayShownVersion = _overlay.Version;
        }

        return texture;
    }

    private Texture2D StripTexture(int width)
    {
        if (_strip is not null && _stripWidth == width)
        {
            return _strip;
        }

        _strip?.Dispose();
        _strip = new Texture2D(GraphicsDevice, width, FrameLayout.StripHeight, false, SurfaceFormat.Color);
        int[] pixels = SaveStrip.Render(_glyphs, _savePathText, width);
        FrameUpload.ToRgba(pixels, pixels);
        _strip.SetData(pixels);
        _stripWidth = width;
        return _strip;
    }

    void IGameHost.StartGen(GenHandoff handoff)
    {
        _scene.GenText = new GenText(handoff.Adapter);
        _scene.Gen = new GenSession(handoff, _storage);
        UpdateGenTitle(_scene.Gen);
    }

    private void StartOut(GenSession gen, OutHandoff handoff)
    {
        Present();
        try
        {
            _scene.Out = OutSession.Start(handoff, _storage, _outAssets.ReadAsset);
            _scene.Out.FreeTurning = _overlay.FreeTurningEnabled;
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
        Window.Title = gen.Screen switch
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

    void IGameHost.Present() => Present();

    void IGameHost.SetTitle(string title) => Window.Title = title;

    byte[] IGameHost.ReadCastleFile(VideoAdapter adapter) =>
        File.ReadAllBytes(LauncherAssets.CastleFilePath(_gameDirectory, adapter));

    // Draws the scene and shows it at once rather than at the next Draw (before a modal dialog or the launch of OUT).
    private void Present()
    {
        DrawFrame();
        if (_frame is not null)
        {
            RenderToScreen();
            GraphicsDevice.Present();
        }
    }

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
        _overlayShownVersion = -1;
        _runner.PrepareFrame();
        _composer.Compose(_scene);
        PlayFrameSounds();
        if (_frame is null)
        {
            return;
        }

        FrameUpload.ToRgba(_composer.Buffer.Pixels, _upload);
        _frame.SetData(_upload);
        DrawSidePanel();
    }

    // The side panel is redrawn with every frame from the same session, so it never lags the game; the layout follows what was drawn.
    private void DrawSidePanel()
    {
        _panelShown = _panelFrame is not null && _panel.IsVisible;
        if (_panelShown)
        {
            _composer.ComposeSidePanel(_panel);
            FrameUpload.ToRgba(_composer.Panel.Pixels, _panelUpload);
            _panelFrame!.SetData(_panelUpload);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _speakerSink?.Dispose();
            _frame?.Dispose();
            _overlayFrame?.Dispose();
            _panelFrame?.Dispose();
            _strip?.Dispose();
            _batch?.Dispose();
            _graphics.Dispose();
        }

        base.Dispose(disposing);
    }
}
