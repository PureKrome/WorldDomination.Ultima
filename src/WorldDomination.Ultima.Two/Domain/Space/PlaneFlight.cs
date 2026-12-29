using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The plane half of the <c>L</c> command (<c>39fa-3b8f</c>). The plane needs a BRASS BUTTON, takes off to the north and then moves one cell every round, over any terrain, until
/// <c>L</c> lands it on a cell whose tile is 8. The four direction keys turn it. The flight is one command: it takes no food, and no monster, countdown or era gate moves until it
/// ends. Evidence: docs/ultima2/exe/ULTIMAII-space.md, "The plane".
/// </summary>
public sealed class PlaneFlight
{
    private const byte PlaneAvatar = 0x26;
    private const byte LandingTile = 8;
    private const byte WrapMask = 0x3f;
    private const byte ForceFieldView = 0x2e;

    private const string Echo = "LAUNCH--PLANE"; // 39fd
    private const string ButtonMissing = "\rFUNNY THIS PLANE IS\rMISSING A BRASS BUTTON!"; // 3a15
    private const string Prompt = "\rCMD: "; // 3a53, and the end of every text below but the landing
    private const string LandedText = "LAND PLANE."; // 3b5d
    private const string NotHere = "LAND--NOT HERE!!!!!"; // 3b75

    private readonly OverworldState _state;
    private readonly byte[] _shown = new byte[OverworldState.ViewColumns * OverworldState.ViewRows];
    private int _stepX;
    private int _stepY = -1; // 3a46-3a4d: [21] = 0, [22] = 0xff.

    private PlaneFlight(OverworldState state) => _state = state;

    /// <summary>
    /// The map cells the last <see cref="Step"/> drew, 1 to 200; the host's step time depends on it. The original skips a cell that shows what it showed before
    /// (<c>5b33-5b4b</c>, <c>5c0b-5c23</c>), except the force field and the player's own cell. In flight <c>[54e]</c> is 0xff, which makes it skip unchanged water too.
    /// </summary>
    public int DrawnCells { get; private set; }

    /// <summary>Runs the command up to the start of the flight (<c>39fa-3a5a</c>). The player must be in the plane.</summary>
    public static PlaneLaunchResult Launch(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.AvatarTile != PlaneAvatar)
        {
            throw new ArgumentException("The player is not in the plane.", nameof(state));
        }

        return state.PlayerBytes[SpaceOffsets.BrassButton] == 0
            ? new PlaneLaunchResult(Echo + ButtonMissing, null)
            : new PlaneLaunchResult(Echo + Prompt, new PlaneFlight(state));
    }

    /// <summary>
    /// One round after its sound, wait and key poll (<c>3a6e-3ad9</c>): the key turns or lands the plane, then the plane moves one cell. Do not call it again once the outcome is
    /// not <see cref="PlaneOutcome.Flying"/>.
    /// </summary>
    public PlaneStep Step(PlaneKey key)
    {
        string text = string.Empty;
        switch (key)
        {
            case PlaneKey.North:
                text = Turn(0, -1, "NORTH"); // 3adb
                break;
            case PlaneKey.South:
                text = Turn(0, 1, "SOUTH"); // 3af6
                break;
            case PlaneKey.East:
                text = Turn(1, 0, "EAST"); // 3b11
                break;
            case PlaneKey.West:
                text = Turn(-1, 0, "WEST"); // 3b2c
                break;
            case PlaneKey.Land:
                // 3b56: the whole tile byte is compared; the rocket's test (39ce) drops bit 7 first.
                if (_state.Map.TileAt(_state.X, _state.Y) == LandingTile)
                {
                    return new PlaneStep(PlaneOutcome.Landed, LandedText);
                }

                text = NotHere + Prompt;
                break;
            default:
                break;
        }

        // 3a9b-3ab2.
        _state.X = (byte)((_state.X + _stepX) & WrapMask);
        _state.Y = (byte)((_state.Y + _stepY) & WrapMask);

        // 3ab5-3ad2: inside a map, x = 0 or y = 0 leaves it, also when the plane wrapped round from the far edge.
        if (_state.MapNumber != 0 && (_state.X == 0 || _state.Y == 0))
        {
            var fault = StepRules.TryReturnToWorld(_state);
            return new PlaneStep(fault is null ? PlaneOutcome.LeftSubMap : PlaneOutcome.Faulted, text, fault);
        }

        Draw();
        return new PlaneStep(PlaneOutcome.Flying, text);
    }

    private string Turn(int stepX, int stepY, string word)
    {
        _stepX = stepX;
        _stepY = stepY;
        return word + Prompt;
    }

    // 3ad6 (5ab1). The player's own cell always holds the avatar, so the loop never counts it; it is always drawn (5b8f-5b92, 5c67-5c6a).
    private void Draw()
    {
        for (int i = 0; i < _shown.Length; i++)
        {
            _shown[i] = View(i);
        }

        _state.RefreshView();
        DrawnCells = 1;
        for (int i = 0; i < _shown.Length; i++)
        {
            byte view = View(i);
            if (view != _shown[i] || view == ForceFieldView)
            {
                DrawnCells++;
            }
        }
    }

    private byte View(int index) => _state.ViewCell(index % OverworldState.ViewColumns, index / OverworldState.ViewColumns);
}
