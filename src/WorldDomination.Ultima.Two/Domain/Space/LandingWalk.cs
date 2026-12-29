using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The touchdown after a landing was granted (<c>3961-39f7</c>): the destination's map is loaded, the view starts at the corner (0, 0) and drifts across the map
/// (<see cref="Tick"/>) until a key is pressed; the key chooses the spot, and the rocket survives only when that cell's tile (without bit 7) is <c>8</c>. Otherwise the
/// game goes to <c>player_dies</c> (<c>39d4</c>). Evidence: docs/ultima2/exe/ULTIMAII-space.md.
/// </summary>
public sealed class LandingWalk
{
    private const byte LandingTile = 8;
    private const byte TileMask = 0x7f;
    private const byte YStep = 2;
    private const byte XStepMask = 7;
    private const byte WrapMask = 0x3f;

    private readonly OverworldState _state;

    private LandingWalk(OverworldState state) => _state = state;

    /// <summary>Starts the walk: the map and monsters of <c>[49]</c>, <c>[4a]</c> in the file family the landing chose are loaded (<c>2290</c>), the position is (0, 0) and the view wraps (<c>[12]</c> = 0xff).</summary>
    public static OverworldFault? Begin(OverworldState state, out LandingWalk? walk)
    {
        ArgumentNullException.ThrowIfNull(state);
        walk = null;
        var fault = OverworldState.TryLoad(state.Store, state.Family, state.Era, state.MapNumber, out var maps);
        if (fault is not null)
        {
            return fault;
        }

        state.Map = maps!.Map;
        state.Monsters = maps.Monsters;
        state.X = 0;
        state.Y = 0;
        state.ViewMode = OverworldState.WrapViewMode;
        state.RefreshView();
        walk = new LandingWalk(state);
        return null;
    }

    /// <summary>One drift step (<c>3994-39ae</c>): y moves on by 2, and x by 1 whenever y is then a multiple of 8; both wrap at 64.</summary>
    public void Tick()
    {
        _state.Y = (byte)((_state.Y + YStep) & WrapMask);
        if ((_state.Y & XStepMask) == 0)
        {
            _state.X = (byte)((_state.X + 1) & WrapMask);
        }

        _state.RefreshView();
    }

    /// <summary>
    /// The key was pressed (<c>39bf-39f7</c>). Returns false when the cell is not a landing tile and the player dies (the record's hit points, food, experience and gold
    /// are cleared, as <c>player_dies</c> does). On success the parked-rocket flag is cleared when the landing was on Earth, or set at this cell on a planet.
    /// </summary>
    public bool Touchdown()
    {
        if ((_state.Map.TileAt(_state.X, _state.Y) & TileMask) != LandingTile)
        {
            _state.Die();
            return false;
        }

        byte[] player = _state.PlayerBytes;
        if (_state.Destination == 0)
        {
            player[PlayerOffsets.RocketFlag] = 0;
        }
        else
        {
            player[PlayerOffsets.RocketX] = _state.X;
            player[PlayerOffsets.RocketY] = _state.Y;
            player[PlayerOffsets.RocketFlag] = 1;
        }

        return true;
    }
}
