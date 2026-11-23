using System.Collections.ObjectModel;

namespace WorldDomination.Ultima.One.Domain.Launcher;

public enum VideoAdapter { Cga, Ega, Tandy }

public enum LauncherPhase { Loading, Fizzle, LogoPause, Presents, FirstIntro, SecondIntro, Castle, Curtain, Credits, Complete }

public readonly record struct ScreenText(int Column, int Row, string Value, byte Color);

public readonly record struct GenHandoff(VideoAdapter Adapter, string? OriginalArgument);

public sealed class LauncherSession
{
    public const int Width = 320;
    public const int Height = 200;
    public const double TicksPerSecond = 18.2065;

    private readonly LauncherAssets _assets;
    private readonly string? _originalArgument;
    private readonly byte[] _pixels = new byte[Width * Height];
    private readonly List<ScreenText> _text = [];
    private byte[]? _castle;
    private int _ticks, _fizzleState, _curtainRow, _castleFrames;
    private ushort _randomSeed;
    private bool _keyPending;

    public VideoAdapter Adapter { get; }
    public LauncherPhase Phase { get; private set; } = LauncherPhase.Loading;
    public GenHandoff? Handoff { get; private set; }
    public ReadOnlySpan<byte> Pixels => _pixels;
    public ReadOnlySpan<int> Palette => _assets.Palette(Adapter, Phase == LauncherPhase.Castle);
    public ReadOnlyCollection<ScreenText> Text { get; }

    private bool IsCga => Adapter == VideoAdapter.Cga;
    private byte LogoColor => IsCga ? (byte)1 : (byte)9;
    private byte IntroColor => IsCga ? (byte)3 : (byte)11;
    private byte TextColor => IsCga ? (byte)3 : (byte)15;

    public LauncherSession(LauncherAssets assets, VideoAdapter adapter, string? originalArgument = null)
    {
        if (adapter is not (VideoAdapter.Cga or VideoAdapter.Ega or VideoAdapter.Tandy))
        {
            throw new ArgumentOutOfRangeException(nameof(adapter));
        }

        _assets = assets;
        _originalArgument = originalArgument;
        _randomSeed = assets.InitialRandomSeed;
        Adapter = originalArgument is ['C' or 'c', ..] ? VideoAdapter.Cga : adapter;
        Text = _text.AsReadOnly();

        byte bandColor = IsCga ? (byte)2 : (byte)1;
        for (int y = 0; y < 3; y++)
        {
            _pixels.AsSpan((58 + y) * Width + 112, 89).Fill(bandColor);
            _pixels.AsSpan((74 + y) * Width + 112, 89).Fill(bandColor);
        }
        Write(assets.Loading, TextColor);
    }

    public void Start(ReadOnlySpan<byte> castleFile)
    {
        if (Phase != LauncherPhase.Loading)
        {
            throw new InvalidOperationException("The launcher intro has already started.");
        }

        _castle = LauncherAssets.DecodeCastle(castleFile, Adapter);
        BeginFizzle();
    }

    public void PressKey(DosKey key)
    {
        if (key.IsAccepted && Phase is not (LauncherPhase.Curtain or LauncherPhase.Credits or LauncherPhase.Complete))
        {
            _keyPending = true;
        }
    }

    // A host supplies DOS timer ticks; the return value indicates that the display or handoff changed.
    public bool Tick()
    {
        switch (Phase)
        {
            case LauncherPhase.Fizzle:
                if (_keyPending)
                {
                    BeginTitle();
                }
                else
                {
                    AdvanceFizzle();
                }

                return true;

            case LauncherPhase.LogoPause:
                if (--_ticks != 0)
                {
                    return false;
                }

                Write(_assets.LogoCaption, IntroColor);
                Enter(LauncherPhase.Presents, 45);
                return true;

            case LauncherPhase.Presents:
                if (--_ticks != 0)
                {
                    return false;
                }

                _text.Clear();
                Write(_assets.FirstIntro, IntroColor);
                Enter(LauncherPhase.FirstIntro, 75);
                return true;

            case LauncherPhase.FirstIntro:
            case LauncherPhase.SecondIntro:
                if (_keyPending)
                {
                    BeginTitle();
                }
                else if (--_ticks != 0)
                {
                    return false;
                }
                else if (Phase == LauncherPhase.FirstIntro)
                {
                    _text.Clear();
                    Write(_assets.SecondIntro, IntroColor);
                    Enter(LauncherPhase.SecondIntro, 75);
                }
                else
                {
                    _text.Clear();
                    _castle!.CopyTo(_pixels, 0);
                    _castleFrames = 0;
                    Enter(LauncherPhase.Castle, 3);
                }
                return true;

            case LauncherPhase.Castle:
                if (--_ticks != 0)
                {
                    return false;
                }

                DrawFlag(123);
                if (_keyPending)
                {
                    BeginTitle();
                }
                else
                {
                    DrawFlag(196);
                    if (++_castleFrames == 100)
                    {
                        BeginFizzle();
                    }
                    else
                    {
                        _ticks = 3;
                    }
                }
                return true;

            case LauncherPhase.Curtain:
                for (int i = 0; i < 4; i++, _curtainRow++)
                {
                    DrawLogoRow(_curtainRow);
                    DrawLogoRow(63 - _curtainRow);
                }
                if (_curtainRow == 32)
                {
                    Write(_assets.Credits, TextColor);
                    Enter(LauncherPhase.Credits, 60);
                }
                return true;

            case LauncherPhase.Credits:
                if (--_ticks != 0)
                {
                    return false;
                }

                Handoff = new GenHandoff(Adapter, _originalArgument);
                Enter(LauncherPhase.Complete);
                return true;

            default:
                return false;
        }
    }

    private void BeginFizzle()
    {
        Clear();
        _fizzleState = 1;
        Enter(LauncherPhase.Fizzle);
    }

    private void AdvanceFizzle()
    {
        const int rows = 31, columns = 69;
        for (int i = 0; i < 256; i++)
        {
            var (row, column) = Math.DivRem(_fizzleState, columns);
            if (row < rows)
            {
                for (int x = column; x < 4 * columns; x += columns)
                {
                    PlotLogo(row, x, fizzle: true);
                    PlotLogo(row + rows, x, fizzle: true);
                }
            }

            _fizzleState = (_fizzleState >> 1) ^ ((_fizzleState & 1) == 0 ? 0 : 0xCA0);
            if (_fizzleState == 1)
            {
                _pixels[0x33 * Width + 0x59] = LogoColor; // Cell zero is unreachable in the LFSR.
                Enter(LauncherPhase.LogoPause, 5);
                break;
            }
        }
    }

    private void DrawLogoRow(int row)
    {
        for (int x = 0; x < LauncherAssets.LogoColumns; x++)
        {
            PlotLogo(row, x, fizzle: false);
        }
    }

    private void PlotLogo(int row, int column, bool fizzle)
    {
        if (_assets.LogoPixel(row, column, fizzle))
        {
            _pixels[(20 + row) * Width + 20 + column] = LogoColor;
        }
    }

    private void DrawFlag(int x0)
    {
        // 1000:3b96: ROR16(seed + 9248h, 3), then repeatedly subtract hi-lo until AX <= hi-lo.
        _randomSeed = unchecked((ushort)(_randomSeed + 0x9248));
        _randomSeed = unchecked((ushort)((_randomSeed >> 3) | (_randomSeed << 13)));
        const int low = 1, high = 239;
        int roll = _randomSeed & 0x3ff;
        while (roll > high - low)
        {
            roll -= high - low;
        }

        int frame = (roll + low) / 80;
        for (int y = 0; y < 7; y++)
        {
            for (int x = 0; x < 7; x++)
            {
                _pixels[(55 + y) * Width + x0 + x] = _assets.FlagPixel(frame, x, y)
                    ? (IsCga ? (byte)2 : (byte)10)
                    : (IsCga ? (byte)1 : (byte)11);
            }
        }
    }

    private void BeginTitle()
    {
        Clear();
        _keyPending = false;
        _curtainRow = 0;
        Enter(LauncherPhase.Curtain);
    }

    private void Clear()
    {
        Array.Clear(_pixels);
        _text.Clear();
    }

    private void Write(LauncherAssets.TextLine[] lines, byte color)
    {
        foreach (var line in lines)
        {
            _text.Add(new(line.Column, line.Row, line.Value, color));
        }
    }

    private void Enter(LauncherPhase phase, int ticks = 0)
    {
        Phase = phase;
        _ticks = ticks;
    }
}
