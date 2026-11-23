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
    private GenSession? _gen;
    private GenText? _genText;
    private OutSession? _out;
    private readonly byte[] _outPixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
    private string _outCommand = "Arrow keys to move";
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

            _outCommand = FinishAim(session, aim);
        }
        else if (session.Zone != OutZone.Dungeon &&
            (letter == Keys.A || ToAttackShortcut(key) is not null))
        {
            _outCommand = DescribeAttack(session.BeginAttack(ToAttackShortcut(key)), session);
        }
        else if (letter == Keys.C && session.Zone != OutZone.Dungeon)
        {
            _ = session.BeginCast();
            _outCommand = session.CastLine;
        }
        else if (letter == Keys.F)
        {
            var fire = session.BeginFire();
            _outCommand = fire == OutAttackResult.CannotAttack ? session.FireRefusal : DescribeAttack(fire, session);
        }
        else if (letter == Keys.E)
        {
            _outCommand = session.Enter() switch
            {
                OutEnterResult.Entered or OutEnterResult.Landmark => "Entering...", // 52ab: DS:0bb0 + DS:0bb6.
                OutEnterResult.OtherLocation => "Location not supported.",
                OutEnterResult.Unavailable unavailable => unavailable.Problem,
                _ => "Enter?" // DS:0bb0 + DS:0235.
            };
        }
        else if (letter == Keys.Q)
        {
            string? problem = session.Save();
            _outCommand = session.Zone != OutZone.Overworld ? "Quit - only allowed outdoors!"
                : problem is null ? "Game saved." : "Save failed.";
            if (problem is not null && session.Zone == OutZone.Overworld)
            {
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
            _outCommand = DescribeDungeonCommand(session.NavigateDungeon(command), command, session);
        }
        else if (session.Zone == OutZone.Dungeon && ToAttackShortcut(key) is not null)
        {
            _outCommand = DescribeDungeonCommand(
                session.NavigateDungeon(DungeonCommand.Attack),
                DungeonCommand.Attack,
                session);
        }
        else if (session.Zone != OutZone.Dungeon && ToOutDirection(key) is { } direction)
        {
            var moved = session.Move(direction);
            _outCommand = session.MoveText ?? DescribeMove(moved, direction);
        }
        else if (letter == Keys.Space && session.Pass())
        {
            _outCommand = "Pass";
        }
        else
        {
            return false;
        }

        DrawFrame();
        return true;
    }

    private static string FinishAim(OutSession session, OutDirection? aim)
    {
        if (!session.IsCasting)
        {
            return DescribeAttack(session.FinishAttack(aim), session);
        }

        _ = session.FinishCast(aim);
        return session.CastLine;
    }

    private static OutDirection? ToAttackShortcut(Keys key) => key switch
    {
        Keys.D4 or Keys.NumPad4 => OutDirection.West,
        Keys.D6 or Keys.NumPad6 => OutDirection.East,
        Keys.D8 or Keys.NumPad8 => OutDirection.North,
        Keys.D2 or Keys.NumPad2 => OutDirection.South,
        _ => null
    };

    private static string DescribeAttack(OutAttackResult result, OutSession session) => result switch
    {
        OutAttackResult.AwaitingDirection => session.IsFiring ? session.FirePrompt : "Attack - direction?",
        OutAttackResult.CannotAttack => session.AttackRefusal,
        OutAttackResult.NoTarget => "Nothing there.",
        OutAttackResult.Missed => "Missed.",
        OutAttackResult.Hit => "Hit.",
        OutAttackResult.Killed => "Killed.",
        _ => "Attack cancelled."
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

    private static string DescribeDungeonCommand(
        DungeonCommandResult result,
        DungeonCommand command,
        OutSession session) => result switch
    {
        DungeonCommandResult.Moved => "Forward",
        DungeonCommandResult.Blocked => "Forward - path blocked!",
        DungeonCommandResult.Turned when command == DungeonCommand.TurnLeft => "Turn left",
        DungeonCommandResult.Turned when command == DungeonCommand.TurnRight => "Turn right",
        DungeonCommandResult.Turned => "Turn around",
        DungeonCommandResult.FoundDoor => "Thou dost find a secret door!",
        DungeonCommandResult.FoundNothing => "Nothing.",
        DungeonCommandResult.NoLadder => "K-Limb what?", // DS:0cdc + DS:0ce3.
        DungeonCommandResult.FaceLadder => "K-Limb", // 581a: DS:0cdc, then DS:0cea on its own line.
        DungeonCommandResult.AmbushBlocked => "Open coffin", // 59d7: 58f8 spawns nothing and prints nothing.
        DungeonCommandResult.Ascended or DungeonCommandResult.Exited => $"Up to level {session.DungeonFloor ?? 0}",
        DungeonCommandResult.Descended => $"Down to level {session.DungeonFloor}",
        DungeonCommandResult.Passed => "Pass",
        DungeonCommandResult.CannotAttack => session.AttackRefusal,
        DungeonCommandResult.NoTarget => "Nothing there.",
        DungeonCommandResult.Missed => "Missed.",
        DungeonCommandResult.Hit => "Hit!",
        DungeonCommandResult.Killed => "Killed!",
        DungeonCommandResult.NothingToOpen when command == DungeonCommand.Unlock => "Unlock chest - none here!", // 7b63: DS:163d, DS:0d20.
        DungeonCommandResult.NothingToOpen => "Open coffin - none here!", // 59d7: DS:0d18, DS:0d20.
        DungeonCommandResult.Ambushed => "Open coffin", // 59d7: 58f8 spawns the monster silently.
        DungeonCommandResult.Trapped => "Unlock chest", // 7b63: the trap text follows on its own line.
        DungeonCommandResult.Looted => "Thou dost find treasure!",
        DungeonCommandResult.NoSpell => "Out of that spell.",
        DungeonCommandResult.SpellFailed => "Spell failed.",
        DungeonCommandResult.NoSpellEffect => "No effect.",
        DungeonCommandResult.LadderCreated => "Ladder created!",
        DungeonCommandResult.Teleported => "Teleported!",
        DungeonCommandResult.FieldCreated => "Force field created!",
        DungeonCommandResult.FieldDestroyed => "Force field destroyed!",
        DungeonCommandResult.StalledRoll => "Damage roll cannot finish.",
        _ => ""
    };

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
        if (session.IsAiming)
        {
            _outCommand = FinishAim(session, null);
        }
        else if (PressOutInteraction(session, key))
        {
            return;
        }
        else if (char.ToUpperInvariant(key) == 'N' && session.ToggleSound() is { } soundOn)
        {
            _outCommand = soundOn ? "Noise on" : "Noise off"; // OUT strings 1d48:0d0c and 0d0f.
        }
        else if (session.UnknownKey(key))
        {
            _outCommand = "Huh?";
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

        _outCommand = session.InteractionText;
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

    private static string DescribeMove(OutMoveResult result, OutDirection direction) => result switch
    {
        OutMoveResult.Moved => direction.ToString(),
        OutMoveResult.InteriorBlocked => "Blocked!",
        OutMoveResult.ExitedInterior => string.Empty,
        _ => throw new ArgumentOutOfRangeException(nameof(result))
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

    private void AdvanceOut(OutSession session)
    {
        long ticks = (long)((Int128)Stopwatch.GetElapsedTime(_outClockStart).Ticks * PitFrequency
            / (TimeSpan.TicksPerSecond * BiosDivisor));
        bool redraw = false;
        while (_processedOutTicks < ticks)
        {
            _processedOutTicks++;
            bool wasAiming = session.IsAiming;
            bool wasCasting = session.IsCasting;
            bool wasInteracting = session.IsInteracting;
            uint before = session.Turns;
            redraw |= session.AdvanceDosTimerTick();
            if (session.Turns != before)
            {
                _outCommand = wasInteracting ? session.InteractionText
                    : wasCasting ? session.CastLine
                    : wasAiming ? "Attack cancelled." : "Pass";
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
        else if (_out?.PendingSpaceDeparture is not null)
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
        if (_out?.PendingSpaceDeparture is not null)
        {
            DrawSpaceText(graphics, palette);
        }
        else if (_out?.PendingMondainDeparture is not null)
        {
            DrawMondainText(graphics, palette);
        }
        else if (_gen is { Screen: GenScreen.OutHandoff } && _out is null && _genText is { } loadingText)
        {
            // GEN 1000:1643 clears the screen, then 1000:3ad7 draws the OUT-style loading frame.
            GenFrame.DrawLoading(graphics, ToColor(palette[_gen.Adapter == VideoAdapter.Cga ? 2 : 1]), ToColor(palette[^1]), ToColor(palette[0]));
            foreach (var line in loadingText.Lines(_gen))
            {
                DrawText(graphics, line, palette[line.Color]);
            }
        }
        else if (_gen is { } gen && _genText is { } genText)
        {
            using var border = new SolidBrush(ToColor(palette[gen.Adapter == VideoAdapter.Cga ? 2 : 1]));
            using var edge = new Pen(ToColor(palette[^1]));
            int bottom = _out is null ? 193 : OutSession.ViewHeight + 9;
            graphics.FillRectangle(border, 0, 0, 320, 7);
            graphics.FillRectangle(border, 0, 7, 7, bottom - 7);
            graphics.FillRectangle(border, 313, 7, 7, bottom - 7);
            graphics.FillRectangle(border, 0, bottom, 320, 7);
            graphics.DrawRectangle(edge, 7, 7, 305, bottom - 8);
            if (_out is { } outSession)
            {
                // OUT status positions: 1000:bdfb; use host text rendering as in GEN.
                // During death the domain supplies c47c's lines as turn messages, after the killing turn's messages.
                string command = outSession.IsInteracting ? outSession.InteractionText : _outCommand;
                DrawText(graphics, new(1, 21, command, 0), palette[^1]);
                if (!outSession.IsInteracting)
                {
                    int row = 22;
                    foreach (string message in outSession.TurnMessages.TakeLast(3))
                    {
                        DrawText(graphics, new(1, row++, message[..Math.Min(message.Length, 29)], 0), palette[^1]);
                    }
                }
                DrawText(graphics, new(31, 21, $"Hits {outSession.HitPoints,4}", 0), palette[^1]);
                DrawText(graphics, new(31, 22, $"Food {outSession.Food,4}", 0), palette[^1]);
                DrawText(graphics, new(31, 23, $"Exp. {outSession.Experience,4}", 0), palette[^1]);
                DrawText(graphics, new(31, 24, $"Coin {outSession.Coins,4}", 0), palette[^1]);
                if (outSession.DungeonFloor is { } floor && !outSession.HidesDungeonLabels)
                {
                    DrawText(graphics, new(16, 0, $"Level {floor}", 0), palette[^1]);
                    DrawText(graphics, new(16, 19, $"{outSession.DungeonFacing}", 0), palette[^1]);
                }

                if (outSession.InteractionCells.Count > 0)
                {
                    // bfe6 and b9e2 clear the view and place text; colours follow DS:3a70, 3a74 and 3a76 (b2ae).
                    bool cga = gen.Adapter == VideoAdapter.Cga;
                    using var clear = new SolidBrush(ToColor(palette[0]));
                    graphics.FillRectangle(clear, 9, 9, OutSession.ViewWidth - 2, OutSession.ViewHeight - 2);
                    foreach (var cell in outSession.InteractionCells)
                    {
                        int rgb = cell.Color switch
                        {
                            OutTextColor.Readied => palette[cga ? 1 : 0xc],
                            OutTextColor.Normal => palette[cga ? 3 : 0xb],
                            _ => palette[^1]
                        };
                        DrawText(graphics, new(cell.Column, cell.Row, cell.Text, 0), rgb);
                    }
                }
                else if (outSession.IsInteracting && outSession.InteractionLines.Count > 0)
                {
                    DrawOutInteraction(
                        graphics,
                        outSession.InteractionLines,
                        palette[0],
                        palette[^1]);
                }
            }
            else
            {
                GenFrame.DrawNotches(graphics, ToColor(palette[0]), bottom: true);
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

        Invalidate();
    }

    private void DrawOutInteraction(
        Graphics graphics,
        IReadOnlyList<string> lines,
        int background,
        int foreground)
    {
        const int rows = 14;
        using var fill = new SolidBrush(ToColor(background));
        graphics.FillRectangle(fill, 9, 9, OutSession.ViewWidth - 2, OutSession.ViewHeight - 2);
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
