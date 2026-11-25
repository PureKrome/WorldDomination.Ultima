using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;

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
    private readonly int[] _rgb = new int[LauncherSession.Width * LauncherSession.Height];
    private readonly Font _font = new("Consolas", 10, GraphicsUnit.Pixel);
    private readonly StringFormat _glyphFormat = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
    };
    private long _processedTicks;
    private long _outClockStart;
    private long _processedOutTicks;
    private int _outCursorPhase;
    private GenSession? _gen;
    private GenText? _genText;
    private OutSession? _out;
    private readonly byte[] _outPixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
    private readonly PcSpeakerPlayer _speaker = new();

    public LauncherWindow(LauncherSession session, string gameDirectory, PlayerSlotStorage storage)
    {
        _session = session;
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

    // 3ad7 in the adapter's frame (DS:2042) and bright (DS:2040) colours.
    private void PaintGenBorder(ReadOnlySpan<int> palette) => GenBorder.Paint(
        _rgb,
        palette[_gen?.Adapter == VideoAdapter.Cga ? 2 : 1],
        palette[^1],
        palette[0]);

    // 3ade: SPACE sets no video mode and clears nothing before the lift-off countdown (3a4e), so OUT's last frame stays
    // on screen under it until the first SPACE draw.
    private bool ShowsSpaceLiftOffOverOut =>
        _out?.PendingSpaceDeparture is not null && _space is null && _spaceLoadError is null;

    private bool ShowsSpaceView => _out?.PendingSpaceDeparture is not null && !ShowsSpaceLiftOffOverOut;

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
        else if (ShowsSpaceView)
        {
            DrawSpacePixels(palette);
        }
        else if (_out is { PendingMondainDeparture: not null })
        {
            DrawMondainPixels(palette);
        }
        else if (_out is { } overworld)
        {
            // OUT view starts at (8, 8) in the shared 320 × 200 frame.
            const int border = 8;
            Array.Fill(_rgb, palette[0]);

            // GEN 3ad7 drew the whole frame before it launched OUT; OUT clears only the view and the message area.
            PaintGenBorder(palette);
            overworld.DrawView(_outPixels);
            _speaker.Play(overworld.TakeSounds());
            for (int y = 0; y < OutSession.ViewHeight; y++)
            {
                for (int x = 0; x < OutSession.ViewWidth; x++)
                {
                    _rgb[(y + border) * _frame.Width + x + border] = palette[_outPixels[y * OutSession.ViewWidth + x]];
                }
            }
        }
        else if (_gen is { Screen: GenScreen.OutHandoff } && _genText is not null)
        {
            // GEN 1000:1643 clears the screen, then 1000:3ad7 draws the loading frame.
            Array.Fill(_rgb, palette[0]);
            PaintGenBorder(palette);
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
        if (ShowsSpaceView)
        {
            DrawSpaceText(graphics, palette);
        }
        else if (_out?.PendingMondainDeparture is not null)
        {
            DrawMondainText(graphics, palette);
        }
        else if (_gen is { Screen: GenScreen.OutHandoff } && _out is null && _genText is { } loadingText)
        {
            foreach (var line in loadingText.Lines(_gen))
            {
                DrawText(graphics, line, palette[line.Color]);
            }
        }
        else if (_gen is { } gen && _genText is { } genText)
        {
            using var border = new SolidBrush(ToColor(palette[gen.Adapter == VideoAdapter.Cga ? 2 : 1]));
            using var edge = new Pen(ToColor(palette[^1]));
            if (_out is { } outSession)
            {
                // OUT colour roles (b2ae): text DS:3a76, the warning DS:3a74 and the plain white DS:3a70.
                bool cga = gen.Adapter == VideoAdapter.Cga;
                int normal = palette[cga ? 3 : 0xb], warning = palette[cga ? 1 : 0xc];
                // add3 and ac0a keep four message rows; row 24 is the line being typed.
                var rows = outSession.MessageRows;
                for (int i = 0; i < rows.Count; i++)
                {
                    DrawText(graphics, new(1, 21 + i, rows[i], 0), normal);
                }

                // bdfb: the DS:26c6.. labels at column 31 and the four-wide values at column 36; bc8f and bcfa draw
                // hit points and food below 100 in the warning colour.
                var values = outSession.StatusValues; // bc8f, bcfa, bd65 and bdb0 redraw at fixed points of an attack.
                for (int i = 0; i < values.Count; i++)
                {
                    DrawText(graphics, new(31, 21 + i, outSession.StatusLabels[i], 0), normal);
                    DrawText(graphics, new(36, 21 + i, $"{values[i],4}", 0), i < 2 && values[i] < 100 ? warning : normal);
                }

                if (outSession.DungeonLevelLabel is { } level && outSession.DungeonFacingLabel is { } facing && !outSession.HidesDungeonLabels)
                {
                    DrawText(graphics, new(16, 0, level, 0), normal);
                    DrawText(graphics, new(17, 19, facing, 0), normal);
                }

                if (outSession.InteractionCells.Count > 0)
                {
                    // bfe6 and b9e2 clear the view and place text; colours follow DS:3a70, 3a74 and 3a76 (b2ae).
                    ClearOutBox(graphics, outSession, palette[0], palette[cga ? 2 : 1]);
                    foreach (var cell in outSession.InteractionCells)
                    {
                        int rgb = cell.Color switch
                        {
                            OutTextColor.Readied => palette[cga ? 1 : 0xc],
                            OutTextColor.Normal => palette[cga ? 3 : 0xb],
                            _ => palette[^1]
                        };
                        if (cell.Text is "►" or "◄")
                        {
                            // a3ea and a48c: the caps are pixels, not text.
                            DrawOutCap(graphics, palette, new(cell.Column, cell.Row, cell.Text == "►"));
                        }
                        else
                        {
                            DrawText(graphics, new(cell.Column, cell.Row, cell.Text, 0), rgb);
                        }
                    }
                }
                else if (outSession.IsInteracting && outSession.InteractionLines.Count > 0)
                {
                    ClearOutBox(graphics, outSession, palette[0], palette[cga ? 2 : 1]);
                    DrawOutInteraction(graphics, outSession.InteractionLines, normal);
                }

                DrawOutFurniture(graphics, palette, outSession);
            }
            else
            {
                // 05b2: the GEN screens' own border ends at row 199, so it takes the 048a notches at the bottom too.
                const int bottom = 193;
                graphics.FillRectangle(border, 0, 0, 320, 7);
                graphics.FillRectangle(border, 0, 7, 7, bottom - 7);
                graphics.FillRectangle(border, 313, 7, 7, bottom - 7);
                graphics.FillRectangle(border, 0, bottom, 320, 7);
                graphics.DrawRectangle(edge, 7, 7, 305, bottom - 8);
                GenFrame.DrawNotches(graphics, ToColor(palette[0]));
                foreach (var line in genText.Lines(gen))
                {
                    DrawText(graphics, line, palette[line.Color]);
                }

                foreach (var cap in genText.Caps(gen))
                {
                    GenFrame.DrawCap(graphics, cap, border.Color, edge.Color);
                }
            }
        }
        else
        {
            foreach (var line in _session.Text)
            {
                DrawText(graphics, line, palette[line.Color]);
            }
        }

        if (ShowsSpaceLiftOffOverOut)
        {
            DrawSpaceLiftOffText(graphics, palette);
        }

        Invalidate();
    }

    // Clears the box area for an OUT interaction. The view behind stays visible except for the full-view boxes.
    private static void ClearOutBox(Graphics graphics, OutSession session, int background, int frame)
    {
        using var fill = new SolidBrush(ToColor(background));
        if (session.InteractionFramesBox)
        {
            // 21c2: a074(0x1f,0x17,0x11f,0x7f,0) clears x 31 to 287 and y 23 to 127, inclusive.
            graphics.FillRectangle(fill, 31, 23, 257, 105);

            // 2168: a88b and a869 draw a 1-pixel frame at x 34 to 284 and y 26 to 124, in DS:3a72.
            using var pen = new Pen(ToColor(frame));
            graphics.DrawRectangle(pen, 34, 26, 250, 98);
        }
        else if (session.InteractionClearsWindow)
        {
            // 5e4f: a074(0x27,0x30,0x118,0x78,0) clears x 39 to 280 and y 48 to 120, inclusive.
            graphics.FillRectangle(fill, 39, 48, 242, 73);
        }
        else
        {
            graphics.FillRectangle(fill, 9, 9, OutSession.ViewWidth - 2, OutSession.ViewHeight - 2);
        }
    }

    private void DrawOutInteraction(Graphics graphics, IReadOnlyList<string> lines, int foreground)
    {
        const int rows = 14;
        for (int i = 0; i < lines.Count; i++)
        {
            DrawText(graphics, new(2 + 19 * (i / rows), 4 + i % rows, lines[i], 0), foreground);
        }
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
            _savePathTip.Dispose();
            _speaker.Dispose();
        }
        base.Dispose(disposing);
    }
}
