using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>
/// The window: a 4:3 view of the 320 x 200 frame (CGA pixels are not square), the keyboard in, and the frame clock. Everything the game does is in <see cref="GameSession"/>; this class only
/// turns MonoGame events into BIOS keys and the session's pixels into a texture.
/// </summary>
internal sealed class UltimaTwoGame : Game
{
    private readonly GameSession _session;
    private readonly GraphicsDeviceManager _graphics;
    private readonly int[] _upload = new int[ScreenComposer.Width * ScreenComposer.Height];
    private DisplayOptions _display;
    private SpriteBatch? _batch;
    private Texture2D? _frame;
    private MonoGameSpeakerDevice? _speakerDevice;
    private SpeakerSoundPlayer? _speaker;

    public UltimaTwoGame(GameStart start)
    {
        _session = start.Session;
        _display = new DisplayOptions(start.Display);
        _graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = _display.Fullscreen,
            HardwareModeSwitch = false, // Borderless full screen: no display mode change.
            PreferredBackBufferWidth = _display.Fullscreen ? DesktopWidth : _display.WindowWidth,
            PreferredBackBufferHeight = _display.Fullscreen ? DesktopHeight : _display.WindowHeight,
            SynchronizeWithVerticalRetrace = true,
        };
        Window.Title = "Ultima II: The Revenge of the Enchantress";
        Window.AllowUserResizing = true;
        Window.KeyDown += OnKeyDown;
        Window.TextInput += OnTextInput;
        _session.DisplayChanged += OnDisplayChanged;
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromMilliseconds(15);
        InactiveSleepTime = TimeSpan.Zero; // The game keeps its clock when the window is behind another.
    }

    protected override void Initialize()
    {
        base.Initialize();
        SdlWindow.SetMinimumSize(Window.Handle, FrameLayout.MinimumWidth, FrameLayout.MinimumHeight);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _batch = new SpriteBatch(GraphicsDevice);
        _frame = new Texture2D(GraphicsDevice, ScreenComposer.Width, ScreenComposer.Height, false, SurfaceFormat.Color);
        _speakerDevice = new MonoGameSpeakerDevice();
        _speaker = new SpeakerSoundPlayer(_speakerDevice);
        _session.Speaker = _speaker;
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        _session.Advance(gameTime.ElapsedGameTime);
        _speaker?.Feed();
        if (_session.ExitRequested)
        {
            Exit();
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        if (_batch is null || _frame is null)
        {
            return;
        }

        // ARGB ints to the RGBA byte order of SurfaceFormat.Color (little endian: R is the lowest byte).
        var pixels = _session.Pixels;
        for (int i = 0; i < pixels.Length; i++)
        {
            int argb = pixels[i];
            _upload[i] = (argb & unchecked((int)0xFF00FF00)) | ((argb >> 16) & 0xFF) | ((argb & 0xFF) << 16);
        }

        _frame.SetData(_upload);
        int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var frame = _display.Frame(width, height);
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_frame, new Rectangle(frame.X, frame.Y, frame.Width, frame.Height), Color.White);
        _batch.End();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.DisplayChanged -= OnDisplayChanged;
            _speakerDevice?.Dispose();
        }

        base.Dispose(disposing);
    }

    private static int DesktopWidth => GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;

    private static int DesktopHeight => GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;

    // The settings screen kept a window option: size and full screen apply through the GraphicsDeviceManager (full screen is borderless at the desktop size, and leaving it returns to the chosen
    // window size); scaling and pixel shape take effect on the next draw.
    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        _display = new DisplayOptions(_session.Display);
        _graphics.IsFullScreen = _display.Fullscreen;
        _graphics.PreferredBackBufferWidth = _display.Fullscreen ? DesktopWidth : _display.WindowWidth;
        _graphics.PreferredBackBufferHeight = _display.Fullscreen ? DesktopHeight : _display.WindowHeight;
        _graphics.ApplyChanges();
    }

    // Named keys come from KeyDown; printable characters come from TextInput, which knows the keyboard layout and Shift.
    private void OnKeyDown(object? sender, InputKeyEventArgs e)
    {
        bool control = Keyboard.GetState().IsKeyDown(Keys.LeftControl) || Keyboard.GetState().IsKeyDown(Keys.RightControl);
        ushort? key = e.Key switch
        {
            Keys.F1 => null,
            Keys.F2 => null,
            Keys.F3 => null,
            Keys.F4 => null,
            Keys.Escape => BiosKeys.Escape,
            Keys.Enter => BiosKeys.Enter,
            Keys.Back => BiosKeys.Backspace,
            Keys.Up => BiosKeys.Up,
            Keys.Down => BiosKeys.Down,
            Keys.PageUp => BiosKeys.PageUp,
            Keys.PageDown => BiosKeys.PageDown,
            Keys.Left => control ? BiosKeys.CtrlLeft : BiosKeys.Left,
            Keys.Right => control ? BiosKeys.CtrlRight : BiosKeys.Right,
            Keys.S when control => BiosKeys.CtrlS,
            _ => null,
        };

        if (e.Key == Keys.F1)
        {
            _session.ToggleSettings();
        }
        else if (e.Key == Keys.F2)
        {
            _session.ShowWorldMap();
        }
        else if (e.Key == Keys.F3)
        {
            _session.ShowDungeonMap();
        }
        else if (e.Key == Keys.F4)
        {
            _session.ShowConversationLog();
        }
        else if (key is { } value)
        {
            _session.Press(value);
        }
    }

    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (e.Character is >= ' ' and <= '~')
        {
            _session.Press(BiosKeys.Character(e.Character));
        }
    }
}
