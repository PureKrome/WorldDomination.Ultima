using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The plane's flight on the host (<c>39fa-3b8f</c>): <see cref="PlaneFlight"/> holds the rules, this class gives each round its engine sound, its wait and one key poll.
/// Evidence: docs/ultima2/exe/ULTIMAII-space.md, "The plane on the host".
/// </summary>
public sealed partial class GameSession
{
    private PlaneFlight? _plane;

    private void LaunchPlane(OverworldState world)
    {
        var result = PlaneFlight.Launch(world);
        _window.Print(result.Text);
        if (result.Flight is null)
        {
            Refuse(); // 3a42: 0a30.
            return;
        }

        _plane = result.Flight;
        _stage = Stage.Plane;
        _budget = 0;
        StartPlaneRound();
    }

    // 3a5f: every round starts with the engine sound, an action of its own.
    private void StartPlaneRound()
    {
        Sound(SpeakerSound.Sequence5ec7);
        FlushSounds();
    }

    private void RunPlane(double microseconds)
    {
        var world = _world!;
        var flight = _plane!;
        _budget += microseconds;
        while (_stage == Stage.Plane)
        {
            // The draw of the round before is part of this wait; no cell has been drawn before the first.
            double round = PlaneFlightTiming.RoundMicroseconds(_speed, _keys.SoundOff, flight.DrawnCells);
            if (_budget < round)
            {
                return;
            }

            _budget -= round;
            byte? key = _keys.Read(); // 3a68: one poll a round, and no [5d].
            world.RecordSpeed(_speed.Value);
            var step = flight.Step(key switch
            {
                KeyReader.North => PlaneKey.North,
                KeyReader.South => PlaneKey.South,
                KeyReader.East => PlaneKey.East,
                KeyReader.West => PlaneKey.West,
                (byte)'L' => PlaneKey.Land,
                _ => PlaneKey.None
            });
            _window.Print(step.Text);
            if (step.Outcome == PlaneOutcome.Flying)
            {
                RedrawView(freezeWater: true); // 3ad6.
                StartPlaneRound();
                continue;
            }

            _plane = null;
            _budget = 0;
            if (step.Fault is { } fault)
            {
                ShowFault(fault);
                return;
            }

            _stage = Stage.World;
            EndCommand(); // 3b6e, 2471, 2488: 0a33.
        }
    }
}
