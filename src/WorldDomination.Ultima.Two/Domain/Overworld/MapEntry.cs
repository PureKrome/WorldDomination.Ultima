namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The <c>E</c>nter command (<c>cmd_E_enter</c>, <c>3389</c>): picks the sub-map from the terrain under the player (<c>[14] >> 1</c>: 5 village, 6 town, 7 tower,
/// 8 castle, 9 dungeon, 10 sign), saves the world under the current map, then loads the sub-map. The inline texts stay in the EXE; the host prints them.
/// </summary>
internal static class MapEntry
{
    private const byte VillageTerrain = 5;
    private const byte TownTerrain = 6;
    private const byte TowerTerrain = 7;
    private const byte CastleTerrain = 8;
    private const byte DungeonTerrain = 9;
    private const byte SignTerrain = 10;
    private const byte TownStartX = 31;
    private const byte TownStartY = 62;
    private const byte DungeonStart = 5;
    private const byte LastSignEra = 4;

    public static EnterResult Enter(OverworldState state)
    {
        if (state.MapNumber != 0)
        {
            return new EnterResult(EnterOutcome.AlreadyInside);
        }

        if (state.AvatarTile < OverworldState.OnFootAvatarBase)
        {
            return new EnterResult(EnterOutcome.NotOnFoot);
        }

        byte terrain = (byte)(state.TerrainUnderPlayer >> 1);
        return terrain switch
        {
            VillageTerrain => EnterSubMap(state, SubMapKind.Village),
            TownTerrain => EnterSubMap(state, SubMapKind.Town),
            TowerTerrain => EnterSubMap(state, SubMapKind.Tower),
            CastleTerrain => EnterSubMap(state, SubMapKind.Castle),
            DungeonTerrain => EnterSubMap(state, SubMapKind.Dungeon),
            SignTerrain => new EnterResult(EnterOutcome.ReadSign, SignEra: Math.Min(state.Era, LastSignEra)),
            _ => new EnterResult(EnterOutcome.NothingToEnter)
        };
    }

    private static EnterResult EnterSubMap(OverworldState state, SubMapKind kind)
    {
        bool hasTalk = kind is SubMapKind.Village or SubMapKind.Town or SubMapKind.Castle;
        var loadFault = OverworldState.TryLoad(state.Store, state.Family, state.Era, (byte)kind, out var maps);
        byte[]? talk = null;
        loadFault ??= hasTalk ? state.TryLoadTalk(state.Family, state.Era, (byte)kind, out talk) : null;
        if (loadFault is not null)
        {
            return new EnterResult(EnterOutcome.Faulted, Fault: loadFault);
        }

        state.PlayerBytes[PlayerOffsets.SavedX] = state.X;
        state.PlayerBytes[PlayerOffsets.SavedY] = state.Y;
        var saveFault = state.SaveWorld();
        if (saveFault is not null)
        {
            return new EnterResult(EnterOutcome.Faulted, Fault: saveFault);
        }

        state.MapNumber = (byte)kind;
        state.Map = maps!.Map;
        state.Monsters = maps.Monsters;
        if (hasTalk)
        {
            state.Talk = talk!;
            state.X = TownStartX;
            state.Y = TownStartY;
            state.ViewMode = OverworldState.SubMapViewMode;
        }
        else
        {
            state.DungeonLevel = 0;
            state.FacingY = 0;
            state.FacingX = 1;

            // 09f7: E is not a step command, so [26] is 0 when it runs; in a tower or dungeon that byte is the torch light, so it is dark on entry.
            state.StepToggle = 0;
            state.X = DungeonStart;
            state.Y = DungeonStart;
        }

        return new EnterResult(EnterOutcome.Entered, kind);
    }
}
