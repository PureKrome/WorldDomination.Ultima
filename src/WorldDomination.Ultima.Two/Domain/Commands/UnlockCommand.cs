using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>U</c>nlock command (<c>cmd_U_unlock</c>, <c>42f1-437d</c>). After the direction (<c>2362</c>) the target is the cell beside the player. The original tests only the east-west step <c>[19]</c>
/// (<c>4309-430e</c>) and builds the target from <c>[0] + [19]</c> and <c>[1]</c> (<c>4326-4334</c>), so north and south always find no door; the port always uses both steps, so a door opens in every direction (bugs row 19, owner port decision, no faithful option). The target
/// must be the locked door tile <c>0xa0</c> (<c>433a</c>) and a key must be owned (<c>[65]</c>, <c>433e</c>); then one key is used up (<c>435e-4367</c>) and the door cell becomes <c>[14] * 2</c> (<c>436a-4379</c>),
/// the terrain value of the player's own cell doubled. The direction key and its time-out are the host's. The handler has no map test, so a tower or dungeon runs the same rule: it still addresses the map as 64 x 64 (<c>50b3</c>), not as levels, and no shipped tower or dungeon map holds a <c>0xa0</c> byte, so the answer there is always <c>NO DOOR THERE!</c>.
/// Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class UnlockCommand
{
    /// <summary>The text at <c>42f4</c>.</summary>
    public const string Prompt = "UNLOCK DIRECTION-";

    /// <summary>The text at <c>4313</c>.</summary>
    public const string NoDoor = "\nNO DOOR THERE!";

    /// <summary>The text at <c>4348</c>.</summary>
    public const string NoKeys = "\nNO KEYS THAT FIT!";

    /// <summary>The locked door tile (<c>433a</c>).</summary>
    public const byte LockedDoorTile = 0xa0;

    /// <summary>Unlocks towards <paramref name="direction"/> (the key <c>2362</c> read).</summary>
    public static CommandResult Run(OverworldState state, Direction direction)
    {
        ArgumentNullException.ThrowIfNull(state);
        string echo = Prompt + DirectionStep.Word(direction);
        (int dx, int dy) = DirectionStep.Of(direction);
        byte targetX = (byte)(state.X + dx);
        byte targetY = (byte)(state.Y + dy);
        if (!WorldMap.Contains(targetX, targetY))
        {
            return new CommandResult(echo, CommandEnd.OutsideMap);
        }

        if (state.Map.TileAt(targetX, targetY) != LockedDoorTile)
        {
            return new CommandResult(echo + NoDoor, CommandEnd.Beeped);
        }

        byte[] record = state.PlayerBytes;
        if (record[CommandOffsets.Keys] == 0)
        {
            return new CommandResult(echo + NoKeys, CommandEnd.Beeped);
        }

        record[CommandOffsets.Keys] = Bcd.SubtractWithBorrow(record[CommandOffsets.Keys], 1, borrowIn: false, out _);
        state.Map.SetTile(targetX, targetY, (byte)(OwnCell(state) * 2));
        return new CommandResult(echo, CommandEnd.Completed);
    }

    // [14]: the view value of the player's cell (5ab1), or the whole cell byte in a tower or dungeon (6000).
    private static byte OwnCell(OverworldState state) => state.MapNumber < MapLimits.FirstTowerMap
        ? state.TerrainUnderPlayer
        : DungeonFlags.Read(DungeonState.Cells(state), DungeonState.Viewpoint(state)).Here;
}
