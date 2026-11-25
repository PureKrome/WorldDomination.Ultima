using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow : Form
{
    // Nominal PC PIT clock and BIOS divisor. OUT counts timer callbacks, not seconds per turn.
    private const long PitFrequency = 1_193_182, BiosDivisor = 65_536;
    private readonly LauncherSession _session;
    private readonly string _gameDirectory;
    private readonly PlayerSlotStorage _storage;
    private readonly OutAssetReader _outAssets;
    private readonly Label _savePath;
    private readonly ToolTip _savePathTip = new();
    private static readonly Encoding DosEncoding = CodePagesEncodingProvider.Instance.GetEncoding(
        437, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
        ?? throw new InvalidOperationException("Code page 437 is unavailable.");
    private static readonly TimeSpan MinimumLoadingTime = TimeSpan.FromSeconds(3);
    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _loadingClock = new();
    private bool _loadingSkipped;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Bitmap _frame = new(LauncherSession.Width, LauncherSession.Height, PixelFormat.Format32bppRgb);
    private readonly GdiGlyphSource _glyphs = new();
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

    public LauncherWindow(LauncherSession session, string gameDirectory, PlayerSlotStorage storage)
    {
        _session = session;
        _scene = new FrameScene(session);
        _composer = new FrameComposer(_glyphs);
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

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.F4))
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (_out is { } outSession)
        {
            if (outSession.PendingSpaceDeparture is not null)
            {
                QueueSpaceKey(keyData);
                return true;
            }

            if (outSession.PendingMondainDeparture is not null)
            {
                PressMondainKey(keyData);
                return true;
            }

            if ((keyData & (Keys.Alt | Keys.Control)) != 0)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            return PressOutKey(outSession, keyData) || base.ProcessCmdKey(ref msg, keyData);
        }
        else if (_gen is null)
        {
            if (ToDosKey(keyData) is { IsAccepted: true } dosKey)
            {
                if (_session.Phase == LauncherPhase.Loading)
                {
                    _loadingSkipped = true;
                }
                else
                {
                    _session.PressKey(dosKey);
                }
            }
        }
        else if (ToGenControl(keyData) is { } control)
        {
            PressGenKey(control);
        }
        else
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        return true;
    }

    private bool PressOutKey(OutSession session, Keys key)
    {
        Keys letter = key & ~Keys.Shift;
        bool isCommandKey = ToOutDirection(letter) is not null || ToAttackShortcut(key) is not null
            || letter is Keys.A or Keys.C or Keys.E or Keys.F or Keys.Q or Keys.Space
                or Keys.Escape or Keys.Enter or Keys.Back
            // Outside a dungeon, I, K, O, U (and G, H, V) arrive as text and run through OutSession.Interact.
            || session.Zone == OutZone.Dungeon && letter is Keys.I or Keys.K or Keys.O or Keys.U;
        if (!isCommandKey)
        {
            // Ordinary printable input is dispatched by OnKeyPress, not by its key-down message.
            return false;
        }

        AdvanceOut(session);
        if (session.IsDead)
        {
            return false;
        }

        if (session.IsAnimating)
        {
            // DOS leaves the key in the BIOS buffer; it is read once the sound or ac2b wait returns.
            _ = _outTypeAhead.TryEnqueue(new(key, '\0', false));
            return true;
        }

        return DispatchOutKey(session, key);
    }

    private bool DispatchOutKey(OutSession session, Keys key)
    {
        Keys letter = key & ~Keys.Shift;
        if (session.IsInteracting)
        {
            char reply = letter switch
            {
                Keys.Enter => '\r',
                Keys.Back => '\b',
                Keys.Escape => '\u001b',
                Keys.Space => ' ',
                Keys.Left => '\u0001',
                Keys.Right => '\u0002',
                Keys.Up => '\u0003',
                Keys.Down => '\u0004',
                _ => '\0'
            };
            return reply != '\0' && PressOutInteraction(session, reply);
        }

        if (session.IsAiming)
        {
            var aim = ToOutDirection(letter);
            if (aim is null && letter is not (Keys.Escape or Keys.Enter or Keys.Back or Keys.Q))
            {
                // Printable replies arrive through OnKeyPress. Function and OS keys do not cancel aim.
                return false;
            }

            FinishAim(session, aim);
        }
        else if (session.Zone != OutZone.Dungeon &&
            (letter == Keys.A || ToAttackShortcut(key) is not null))
        {
            _ = session.BeginAttack(ToAttackShortcut(key));
        }
        else if (letter == Keys.C && session.Zone != OutZone.Dungeon)
        {
            _ = session.BeginCast();
        }
        else if (letter == Keys.F)
        {
            _ = session.BeginFire();
        }
        else if (letter == Keys.E)
        {
            // The two host-only notices are for cases the port does not run; DOS has no text for them.
            switch (session.Enter())
            {
                case OutEnterResult.OtherLocation:
                    session.Notice("Location not supported.");
                    break;
                case OutEnterResult.Unavailable unavailable:
                    session.Notice(unavailable.Problem);
                    break;
            }
        }
        else if (letter == Keys.Q)
        {
            string? problem = session.Save();
            if (problem is not null && session.Zone == OutZone.Overworld)
            {
                // Save failed is host-only: DOS has no failure text for 5b0e.
                session.Notice("Save failed.");
                DrawFrame();
                MessageBox.Show(
                    this,
                    problem,
                    "Ultima I - OUT save error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return true;
            }
        }
        else if (session.Zone == OutZone.Dungeon && ToDungeonCommand(letter) is { } command)
        {
            NoticeStalledRoll(session, session.NavigateDungeon(command));
        }
        else if (session.Zone == OutZone.Dungeon && ToAttackShortcut(key) is not null)
        {
            NoticeStalledRoll(session, session.NavigateDungeon(DungeonCommand.Attack));
        }
        else if (session.Zone != OutZone.Dungeon && ToOutDirection(key) is { } direction)
        {
            _ = session.Move(direction);
        }
        else if (letter == Keys.Space && session.Pass())
        {
            // 16c1: the line is OutSession.CommandLine.
        }
        else
        {
            return false;
        }

        DrawFrame();
        return true;
    }

    private static void FinishAim(OutSession session, OutDirection? aim)
    {
        if (session.IsCasting)
        {
            _ = session.FinishCast(aim);
        }
        else
        {
            _ = session.FinishAttack(aim);
        }

    }

    private static OutDirection? ToAttackShortcut(Keys key) => key switch
    {
        Keys.D4 or Keys.NumPad4 => OutDirection.West,
        Keys.D6 or Keys.NumPad6 => OutDirection.East,
        Keys.D8 or Keys.NumPad8 => OutDirection.North,
        Keys.D2 or Keys.NumPad2 => OutDirection.South,
        _ => null
    };

    private static DungeonCommand? ToDungeonCommand(Keys key) => key switch
    {
        Keys.Up => DungeonCommand.Forward,
        Keys.Left => DungeonCommand.TurnLeft,
        Keys.Right => DungeonCommand.TurnRight,
        Keys.Down => DungeonCommand.TurnAround,
        Keys.Space => DungeonCommand.Pass,
        Keys.I => DungeonCommand.Search,
        Keys.K => DungeonCommand.Climb,
        Keys.A => DungeonCommand.Attack,
        Keys.O => DungeonCommand.Open,
        Keys.U => DungeonCommand.Unlock,
        Keys.C => DungeonCommand.Cast,
        _ => null
    };

    // The command words are DOS texts (OutSession.CommandLine); only the stalled damage roll is a host notice.
    private static void NoticeStalledRoll(OutSession session, DungeonCommandResult result)
    {
        if (result == DungeonCommandResult.StalledRoll)
        {
            session.Notice("Damage roll cannot finish.");
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (_out?.PendingSpaceDeparture is not null || _out?.PendingMondainDeparture is not null)
        {
            e.Handled = true;
            return;
        }

        if (_gen is null || (_out is not null && (ModifierKeys & (Keys.Alt | Keys.Control)) != 0))
        {
            return;
        }

        e.Handled = true;
        if (char.IsControl(e.KeyChar) || char.IsSurrogate(e.KeyChar))
        {
            return;
        }

        Span<char> character = [e.KeyChar];
        Span<byte> bytes = stackalloc byte[1];
        try
        {
            if (DosEncoding.GetBytes(character, bytes) == 1)
            {
                if (_out is { } session)
                {
                    PressOutText(session, (char)bytes[0]);
                }
                else
                {
                    PressGenKey((char)bytes[0]);
                }
            }
        }
        catch (EncoderFallbackException)
        {
            // There is no DOS key byte for this character.
        }
    }

    private void PressOutText(OutSession session, char key)
    {
        AdvanceOut(session);
        if (session.IsAnimating)
        {
            _ = _outTypeAhead.TryEnqueue(new(Keys.None, key, true)); // Left in the BIOS buffer, as for command keys.
            return;
        }

        DispatchOutText(session, key);
    }

    private void DispatchOutText(OutSession session, char key)
    {
        if (session.IsAiming)
        {
            FinishAim(session, null);
        }
        else if (PressOutInteraction(session, key))
        {
            return;
        }
        else if (char.ToUpperInvariant(key) == 'N' && session.ToggleSound() is not null)
        {
            // 58bd: DS:0d05 and DS:0d0c or DS:0d0f, in OutSession.CommandLine.
        }
        else if (session.UnknownKey(key))
        {
            // 6883: DS:16c6, in OutSession.CommandLine.
        }
        else
        {
            return;
        }

        DrawFrame();
    }

    private bool PressOutInteraction(OutSession session, char key)
    {
        if (!session.Interact(key))
        {
            return false;
        }

        DrawFrame();
        return true;
    }

    private void PressGenKey(char key)
    {
        if (_gen is not { } gen || !gen.PressKey(key))
        {
            return;
        }

        if (gen.Handoff is { } handoff)
        {
            StartOut(gen, handoff);
        }

        UpdateGenTitle(gen);
        DrawFrame();
    }

    private static OutDirection? ToOutDirection(Keys keys) => keys switch
    {
        Keys.Left => OutDirection.West,
        Keys.Right => OutDirection.East,
        Keys.Up => OutDirection.North,
        Keys.Down => OutDirection.South,
        _ => null
    };

    // Maps a WinForms key-down to the INT 21h AH=07 pair DOS would deliver; a lone modifier delivers nothing.
    private static DosKey? ToDosKey(Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        bool alt = (keyData & Keys.Alt) != 0, control = (keyData & Keys.Control) != 0, shift = (keyData & Keys.Shift) != 0;
        const byte otherExtended = 0xff; // Any scan code DOS poll_key ignores.
        if (key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.CapsLock
            or Keys.NumLock or Keys.Scroll or Keys.None)
        {
            return null;
        }

        byte? scan = key switch
        {
            Keys.Left => DosKey.ScanLeft,
            Keys.Right => DosKey.ScanRight,
            Keys.Up => DosKey.ScanUp,
            Keys.Down => DosKey.ScanDown,
            >= Keys.F1 and <= Keys.F10 => (byte)(DosKey.ScanF1 + (key - Keys.F1)),
            Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Insert or Keys.Delete
                or Keys.F11 or Keys.F12 => otherExtended,
            _ => null
        };
        if (scan is { } extended)
        {
            // Shift, Ctrl or Alt change the F-key and arrow scan codes to values DOS ignores.
            return new DosKey(0, alt || control || shift && key >= Keys.F1 ? otherExtended : extended);
        }

        // Alt+key is an extended code in DOS; everything else here produces an ASCII character.
        return alt ? new DosKey(0, otherExtended) : new DosKey(1);
    }

    private static char? ToGenControl(Keys keyData) => keyData switch
    {
        Keys.Left => GenCreation.Left,
        Keys.Right => GenCreation.Right,
        Keys.Up => GenCreation.Up,
        Keys.Down => GenCreation.Down,
        Keys.Enter => '\r',
        Keys.Escape => '\u001b',
        Keys.Back => '\b',
        _ => null
    };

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

    // The BIOS keyboard buffer: keys typed during an attack animation or an ac2b wait are read one after the other once it ends.
    private readonly OutKeyBuffer<OutTypedKey> _outTypeAhead = new();

    private readonly record struct OutTypedKey(Keys Key, char Text, bool IsText);

    private void DrainOutTypeAhead(OutSession session)
    {
        while (!session.IsAnimating && !session.IsDead && _outTypeAhead.TryDequeue(out var typed))
        {
            if (typed.IsText)
            {
                DispatchOutText(session, typed.Text);
            }
            else
            {
                _ = DispatchOutKey(session, typed.Key);
            }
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
            DrainOutTypeAhead(session);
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
            _outTypeAhead.Clear();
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
        _scene.MondainPrompt = _mondainPrompt switch
        {
            Keys.A => MondainPromptKind.Attack,
            Keys.C => MondainPromptKind.Cast,
            Keys.R => MondainPromptKind.Ready,
            _ => MondainPromptKind.None
        };
        _scene.MondainEquipment = _mondainEquipment;
        _scene.MondainIntro = _mondainIntro;
        _scene.MondainStats = _mondainStats;
        _scene.MondainStatsPage = _mondainStatsPage;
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
            _glyphs.Dispose();
            _savePathTip.Dispose();
            _speaker.Dispose();
        }
        base.Dispose(disposing);
    }
}
