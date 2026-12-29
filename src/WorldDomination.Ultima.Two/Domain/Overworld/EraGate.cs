namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The moving era gate of the world map. Once per world-map turn <see cref="Tick"/> counts down and moves the gate (<c>move_era_gate</c>, <c>26f9-2797</c>);
/// stepping onto it (<see cref="Step"/>, <c>2677-26f6</c>) carries the player to another era. The gate is drawn as map byte <c>0xc0</c> (view value <c>0x60</c>).
/// The name "gate" is the behaviour's, not a text in the EXE. Evidence: docs/ultima2/exe/ULTIMAII-state.md, rows <c>[6e]</c>-<c>[70]</c>.
/// </summary>
internal static class EraGate
{
    /// <summary>The map byte of the gate (<c>2784</c>), and the byte <c>2731</c> expects to find before restoring the tile under it.</summary>
    public const byte GateTile = 0xc0;

    /// <summary>The view value of the gate cell (<c>25c5</c>, <c>0xc0 >> 1</c>).</summary>
    public const byte GateViewValue = 0x60;

    private const byte CountdownReload = 8;
    private const byte PositionStep = 2;
    private const byte PositionMask = 7;
    private const byte FirstBlockedTile = 0x14;

    /// <summary>
    /// One world-map turn of the gate (<c>26f9</c>): nothing while a destination is set; otherwise the countdown <c>[6f]</c> loses 1 (a fresh 0 wraps to 0xff) and,
    /// when it reaches 0, the tile under the gate is restored if the gate is still there, the countdown reloads to 8, the position index moves on by 2 (mod 8)
    /// and the gate is stamped at the new cell when the tile there is below <c>0x14</c> (the tile is remembered in <c>[70]</c>).
    /// </summary>
    public static OverworldFault? Tick(OverworldState state)
    {
        byte[] player = state.PlayerBytes;
        if (player[PlayerOffsets.Destination] != 0)
        {
            return null;
        }

        player[PlayerOffsets.GateCountdown]--;
        if (player[PlayerOffsets.GateCountdown] != 0)
        {
            return null;
        }

        byte oldPosition = player[PlayerOffsets.GatePosition];
        byte newPosition = (byte)((oldPosition + PositionStep) & PositionMask);
        if (!EraGateTable.TryGet(state.Era, oldPosition, out byte oldX, out byte oldY)
            || !EraGateTable.TryGet(state.Era, newPosition, out byte newX, out byte newY))
        {
            return new OverworldFault(OverworldFaultKind.GateOutOfRange, string.Empty);
        }

        player[PlayerOffsets.GateCountdown] = CountdownReload;
        player[PlayerOffsets.GatePosition] = newPosition;
        if (state.Map.TileAt(oldX, oldY) == GateTile)
        {
            state.Map.SetTile(oldX, oldY, player[PlayerOffsets.GateUnderTile]);
        }

        byte tile = state.Map.TileAt(newX, newY);
        if (tile < FirstBlockedTile)
        {
            player[PlayerOffsets.GateUnderTile] = tile;
            state.Map.SetTile(newX, newY, GateTile);
        }

        return null;
    }

    /// <summary>
    /// The era the gate leads to from <paramref name="era"/>: the position index halved, plus 1 when that is not below the current era, so the gate
    /// never leads to the current era (<c>26b7-26c6</c>).
    /// </summary>
    public static byte DestinationEra(byte gatePosition, byte era)
    {
        byte target = (byte)(gatePosition >> 1);
        return target < era ? target : (byte)(target + 1);
    }

    /// <summary>
    /// Stepping onto the gate (<c>2677-26f6</c>): the tile under the gate is put back, the view is redrawn, the world is saved under the old era, the new
    /// era's map and monsters are loaded and the player appears at that era's gate cell for the same position index. Nothing changes when a file
    /// cannot be read or the record points past the gate table.
    /// </summary>
    public static OverworldFault? Step(OverworldState state)
    {
        byte[] player = state.PlayerBytes;
        byte newEra = DestinationEra(player[PlayerOffsets.GatePosition], state.Era);
        if (!EraGateTable.TryGet(newEra, player[PlayerOffsets.GatePosition], out byte arriveX, out byte arriveY))
        {
            return new OverworldFault(OverworldFaultKind.GateOutOfRange, string.Empty);
        }

        if (!WorldMap.Contains(state.X, state.Y))
        {
            return new OverworldFault(OverworldFaultKind.PositionOutOfMap, string.Empty);
        }

        var loadFault = OverworldState.TryLoad(state.Store, state.Family, newEra, state.MapNumber, out var maps);
        if (loadFault is not null)
        {
            return loadFault;
        }

        byte vehicle = state.AvatarTile;
        state.Map.SetTile(state.X, state.Y, player[PlayerOffsets.GateUnderTile]);
        state.AvatarTile = (byte)(player[PlayerOffsets.GateUnderTile] >> 1);
        state.RefreshView();
        state.AvatarTile = vehicle;
        player[PlayerOffsets.SavedX] = state.X;
        player[PlayerOffsets.SavedY] = state.Y;
        var saveFault = state.SaveWorld();
        if (saveFault is not null)
        {
            state.Map.SetTile(state.X, state.Y, GateTile);
            state.RefreshView();
            return saveFault;
        }

        state.Era = newEra;
        state.Map = maps!.Map;
        state.Monsters = maps.Monsters;
        state.X = arriveX;
        state.Y = arriveY;
        state.RefreshView();
        return null;
    }
}
