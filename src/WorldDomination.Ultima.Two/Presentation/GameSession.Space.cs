using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The <c>L</c>aunch command on the host: the flight screen (<c>6999-7289</c>) and the touchdown walk (<c>3961-39f7</c>). <see cref="SpaceFlight"/> runs each hyperwarp at once
/// and reports every star pass; the host keeps the passes and shows them at the original's pace. Evidence: docs/ultima2/exe/ULTIMAII-space.md, "Host".
/// </summary>
public sealed partial class GameSession
{
    private const byte PlaneAvatar = 0x26;

    // 4b76: [4bf] and [4c1] are added to a star's or the cross's position.
    private const int PlotOriginX = 16;
    private const int PlotOriginY = 16;

    // 6d83: the cross reaches three pixels each way from the vanishing point.
    private const int CrossArm = 3;

    private readonly Queue<FlightPass> _passes = new();
    private readonly byte[] _starX = new byte[StarField.StarCount];
    private readonly byte[] _starY = new byte[StarField.StarCount];
    private SpaceFlight? _flight;
    private FlightSpeaker _flightSpeaker = new();
    private LandingWalk? _landing;
    private byte _crossX;
    private byte _crossY;
    private int _lastMode;
    private bool _starsShown;

    private sealed record FlightPass(byte[] X, byte[] Y, byte VanishX, byte VanishY, byte Mode, FlightLoop Loop, string Text, FlightReadings Readings, IReadOnlyList<FlightSpeakerEvent> Speaker);

    private readonly record struct FlightReadings(byte Fuel, byte X, byte Y, byte Z);

    // 38b0-395e. The refusals end at 0a33 (38cf, 3920).
    private void Launch(OverworldState world)
    {
        if (world.AvatarTile == PlaneAvatar)
        {
            LaunchPlane(world); // 39fa.
            return;
        }

        _passes.Clear();
        _flightSpeaker = new FlightSpeaker();
        var result = RocketLaunch.Launch(world, _random, KeepPass);
        switch (result.Outcome)
        {
            case LaunchOutcome.Faulted:
                ShowFault(result.Fault!);
                return;
            case LaunchOutcome.Flying:
                break;
            default:
                _window.Print(result.Text);
                EndCommand();
                return;
        }

        // 699a: the mode change clears the screen, so the launch lines are not seen.
        _flight = result.Flight;
        _starsShown = false;
        _lastMode = -1;
        _stage = Stage.Space;
        _budget = 0;
        _loadedPicture = null;
        _video.Clear();
        _cells.Reset(); // 699a: the mode set (4a3e, 4a5e-4a6f).
        _window.Reset();
    }

    private void KeepPass(SpaceFlight flight)
    {
        var x = new byte[StarField.StarCount];
        var y = new byte[StarField.StarCount];
        for (int i = 0; i < StarField.StarCount; i++)
        {
            x[i] = flight.Stars.X(i);
            y[i] = flight.Stars.Y(i);
        }

        _passes.Enqueue(new FlightPass(x, y, flight.Stars.VanishX, flight.Stars.VanishY, flight.Mode, flight.Loop, flight.TakeText(), Readings(flight), flight.TakeSpeakerEvents()));
    }

    private static FlightReadings Readings(SpaceFlight flight) => new(flight.Fuel, flight.PositionX, flight.PositionY, flight.PositionZ);

    private void RunSpace(double microseconds)
    {
        _budget += microseconds;
        var flight = _flight!;
        while (_stage == Stage.Space)
        {
            if (_passes.TryPeek(out var pass))
            {
                double length = CommandTiming.StarPassMicroseconds(_speed, pass.Loop, pass.Mode);
                if (_budget < length)
                {
                    return;
                }

                _budget -= length;
                Show(_passes.Dequeue());
                continue;
            }

            // What the flight printed after its last pass, then its wait for a key.
            PrintFlightText(flight, flight.TakeText());
            _flightSpeaker.Apply(flight.TakeSpeakerEvents(), _keys.SoundOff);

            if (flight.End == SpaceEnd.Landed)
            {
                StartLanding();
                return;
            }

            if (flight.End != SpaceEnd.None)
            {
                EndFlightForGood(flight.End);
                return;
            }

            if (_budget < CommandTiming.StarPassMicroseconds(_speed, FlightLoop.Waiting, flight.Mode))
            {
                return;
            }

            if (_keys.Read() is byte key)
            {
                PressInFlight(flight, key);
            }
            else
            {
                flight.Idle();
            }
        }
    }

    // 6a7a: the panel is drawn just before CMD: and leaves the cursor at the start of row 23.
    private void PrintFlightText(SpaceFlight flight, string text)
    {
        if (flight.Prompt == SpacePrompt.Command && text.EndsWith(PromptText, StringComparison.Ordinal))
        {
            _window.Print(text[..^PromptText.Length]);
            _window.DrawFlightStatus(flight.Fuel, flight.PositionX, flight.PositionY, flight.PositionZ);
            text = PromptText;
        }

        _window.Print(text);
    }

    private void PressInFlight(SpaceFlight flight, byte key)
    {
        if (flight.Prompt == SpacePrompt.Command)
        {
            // 6cc4: the cross is erased before the heading changes; the next pass draws it again.
            DrawCross(_crossX, _crossY, set: false);
            flight.Press(key switch
            {
                KeyReader.North => SpaceKey.North,
                KeyReader.South => SpaceKey.South,
                KeyReader.East => SpaceKey.East,
                KeyReader.West => SpaceKey.West,
                (byte)'H' => SpaceKey.Hyperwarp,
                (byte)'L' => SpaceKey.Land,
                _ => SpaceKey.Other
            });
        }
        else if (key is >= FirstDigit and <= LastDigit)
        {
            flight.EnterDigit((byte)(key - FirstDigit));
        }
    }

    // 6b3d-6c8b: the cross, then each star is erased (not in mode 0, which leaves the streaks) and plotted at its new place.
    private void Show(FlightPass pass)
    {
        // 6a4b draws the panel before the first pass, 6e4c again after the mode 0 passes.
        if (_lastMode < 0 || (_lastMode == 0 && pass.Mode != 0))
        {
            var (fuel, x, y, z) = pass.Readings;
            _window.DrawFlightStatus(fuel, x, y, z);
        }

        SoundFlightPass(pass);
        _window.Print(pass.Text);
        _lastMode = pass.Mode;
        _crossX = pass.VanishX;
        _crossY = pass.VanishY;
        DrawCross(_crossX, _crossY, set: true);
        for (int i = 0; i < StarField.StarCount; i++)
        {
            if (pass.Mode != 0 && _starsShown)
            {
                _video.AndNotPixel(PlotOriginX + _starX[i], PlotOriginY + _starY[i]);
            }

            _starX[i] = pass.X[i];
            _starY[i] = pass.Y[i];
            _video.OrPixel(PlotOriginX + _starX[i], PlotOriginY + _starY[i]);
        }

        _starsShown = true;
    }

    private void DrawCross(byte x, byte y, bool set)
    {
        for (int step = -CrossArm; step <= CrossArm; step++)
        {
            Plot(x, y + step);
            if (step != 0)
            {
                Plot(x + step, y);
            }
        }

        void Plot(int column, int row)
        {
            if (set)
            {
                _video.OrPixel(PlotOriginX + column, PlotOriginY + row);
            }
            else
            {
                _video.AndNotPixel(PlotOriginX + column, PlotOriginY + row);
            }
        }
    }

    // 6a77 and 6a74 hang; accepted U2-F2: a key goes back to the title and nothing is written. The sun clears the playfield first (705d).
    private void EndFlightForGood(SpaceEnd end)
    {
        if (end == SpaceEnd.HitTheSun)
        {
            _video.ClearPlayfield();
        }

        _stage = Stage.Wreck;
        _keys.Clear();
    }

    // 3961-3984: the destination's map is loaded and the view drifts until a key.
    private void StartLanding()
    {
        var fault = LandingWalk.Begin(_world!, out _landing);
        if (fault is not null)
        {
            ShowFault(fault);
            return;
        }

        _window.Print("(PRESS ANY KEY)");
        _video.ClearPlayfield();
        _cells.Reset(); // 3964.
        _stage = Stage.Landing;
        _budget = 0;
        _keys.Clear();
    }

    // 3994-39f7: a step, the draw and the delay, then the key.
    private void RunLanding(double microseconds)
    {
        _budget += microseconds;
        double step = CommandTiming.LandingStepMicroseconds(_speed);
        while (_budget >= step)
        {
            _budget -= step;
            _landing!.Tick();
            RedrawView(); // 39ae.
            if (_keys.Read() is not null)
            {
                _stage = Stage.World;
                if (_landing.Touchdown())
                {
                    EndCommand();
                }
                else
                {
                    ShowDeath(_world!);
                }

                return;
            }
        }
    }
}
