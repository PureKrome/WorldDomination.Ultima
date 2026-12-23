using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The tower (map 4) and dungeon (map 5) view of the world state: the cells of the loaded map and what the renderer reads. The original has one map buffer
/// (<c>DS:1800</c>) for every kind of map, so the cells are the state's map bytes and the engine's writes change them.
/// </summary>
public static class DungeonState
{
    private const byte TowerMap = 4;
    private const byte DungeonMapNumber = 5;

    /// <summary>The 16 levels of 16 x 16 cells, sharing the bytes of the state's map.</summary>
    public static DungeonMap Cells(OverworldState state)
    {
        ThrowIfNotInside(state);
        return DungeonMap.Share(state.Map.Cells);
    }

    /// <summary>The level, position and facing the renderer and the movement rules use (<c>[25]</c>, <c>[0]</c>-<c>[3]</c>).</summary>
    public static DungeonViewpoint Viewpoint(OverworldState state)
    {
        ThrowIfNotInside(state);
        return new DungeonViewpoint(state.DungeonLevel, state.X, state.Y, unchecked((sbyte)state.FacingX), unchecked((sbyte)state.FacingY));
    }

    /// <summary>Whether the torch light <c>[26]</c> is on; the renderer draws the scene only then.</summary>
    public static bool IsLit(OverworldState state)
    {
        ThrowIfNotInside(state);
        return state.StepToggle != 0;
    }

    internal static void ThrowIfNotInside(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.MapNumber is not (TowerMap or DungeonMapNumber))
        {
            throw new ArgumentOutOfRangeException(nameof(state), $"Map {state.MapNumber} is not a tower or dungeon.");
        }
    }
}
