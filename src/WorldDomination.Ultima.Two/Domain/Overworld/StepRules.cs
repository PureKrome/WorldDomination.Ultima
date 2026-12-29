namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The rules for one step: the direction handlers (<c>094f-09f1</c>), <c>check_map_exit</c> (<c>2423</c>), the tile effects (<c>248b-251d</c>), the movement
/// countdown (<c>2520</c>) and the per-avatar passage rules (<c>2553-2664</c>). The tile checked is the view value of the neighbour cell
/// (<c>[15]</c>-<c>[18]</c>) from the last <see cref="OverworldState.RefreshView"/>. Evidence: docs/ultima2/exe/ULTIMAII-state.md and the listing around those addresses.
/// </summary>
internal static class StepRules
{
    // View values are named by their rule, not by terrain: only the ship (0x24, FIRE at 35c9) and E (5-10) are proven by the EXE.
    private const byte HitPointDamageView = 0x02;
    private const byte RingFieldTile = 0x2e;
    private const byte RingFieldBurn = 0x10;
    private const byte FoodPerStep = 0x19;
    private const byte HitPointsPerDamageTile = 0x05;
    private const byte ShipOnlyView = 0x00;
    private const byte FootRefusedView8 = 0x08;
    private const byte Horse = 0x22;
    private const byte ShipAvatar = 0x24;
    private const byte PlaneAvatar = 0x26;
    private const byte RocketAvatar = 0x28;
    private const byte PlaneRefusedView = 0x06;
    private const byte FirstRefusedView = 0x16;
    private const byte MapEdge = 0x40;
    private const byte WrapMask = 0x3f;
    private const byte ToggleMask = 0xff;
    private const int HitPointBytes = 2;
    private const int FoodBytes = 3;
    private const byte ViewFlagMask = 0x7f;

    private static readonly byte[] PassableVehicleViews = [0x22, 0x24, 0x26, 0x28, 0x2a, 0x2c, 0x2e, 0x38];

    private enum Passage
    {
        Blocked,
        Open,
        Gate,
        Died
    }

    public static StepResult Step(OverworldState state, Direction direction)
    {
        byte tile = MoveAndRead(state, direction);
        var result = Check(state, tile);
        if (result.Outcome == StepOutcome.Blocked)
        {
            Undo(state, direction);
        }
        else if (result.Outcome == StepOutcome.Moved)
        {
            state.StepToggle ^= ToggleMask;
        }
        else if (result.Outcome == StepOutcome.Faulted)
        {
            Undo(state, direction);
        }

        return result;
    }

    private static byte MoveAndRead(OverworldState state, Direction direction)
    {
        switch (direction)
        {
            case Direction.North:
                state.Y--;
                return state.NorthView;
            case Direction.South:
                state.Y++;
                return state.SouthView;
            case Direction.East:
                state.X++;
                return state.EastView;
            default:
                state.X--;
                return state.WestView;
        }
    }

    private static void Undo(OverworldState state, Direction direction)
    {
        switch (direction)
        {
            case Direction.North:
                state.Y++;
                break;
            case Direction.South:
                state.Y--;
                break;
            case Direction.East:
                state.X--;
                break;
            default:
                state.X++;
                break;
        }
    }

    private static StepResult Check(OverworldState state, byte tile)
    {
        if (state.MapNumber != 0 && (state.X >= MapEdge || state.Y >= MapEdge))
        {
            return LeaveSubMap(state);
        }

        var effects = StepEffects.None;
        byte[] player = state.PlayerBytes;
        byte view = (byte)(tile & ViewFlagMask);
        byte accumulator = view;
        if (view == HitPointDamageView)
        {
            var hitPoints = player.AsSpan(PlayerOffsets.HitPoints, HitPointBytes);
            if (!Bcd.Subtract(hitPoints, HitPointsPerDamageTile))
            {
                return Die(state, effects);
            }

            effects |= StepEffects.TileDamage;
            accumulator = hitPoints[0];
        }

        if (accumulator == RingFieldTile && !CrossRingField(state, ref effects))
        {
            return Die(state, effects);
        }

        if (state.MovementBlockTimer != 0)
        {
            return new StepResult(StepOutcome.Blocked, effects | StepEffects.MovementTimerBlocked);
        }

        return ResolvePassage(state, tile, ref effects);
    }

    private static bool CrossRingField(OverworldState state, ref StepEffects effects)
    {
        byte[] player = state.PlayerBytes;
        if (player[PlayerOffsets.Ring] != 0)
        {
            effects |= StepEffects.RingFieldCrossed;
            return true;
        }

        effects |= StepEffects.RingFieldBurned;
        return Bcd.Subtract(player.AsSpan(PlayerOffsets.HitPoints, 1), RingFieldBurn);
    }

    private static StepResult ResolvePassage(OverworldState state, byte tile, ref StepEffects effects)
    {
        byte view = (byte)(tile & ViewFlagMask);
        Passage passage = state.AvatarTile switch
        {
            RocketAvatar => Passage.Blocked,
            PlaneAvatar => PlanePassage(state, view, ref effects),
            ShipAvatar => view == ShipOnlyView ? Passage.Open : Passage.Blocked,
            Horse => VehiclePassage(state, view, ref effects),
            _ => FootPassage(state, view, ref effects)
        };
        return passage switch
        {
            Passage.Open => Open(state, effects),
            Passage.Gate => Gate(state, effects),
            Passage.Died => Die(state, effects),
            _ => new StepResult(StepOutcome.Blocked, effects)
        };
    }

    private static Passage PlanePassage(OverworldState state, byte view, ref StepEffects effects)
    {
        var passage = VehiclePassage(state, view, ref effects);
        return passage == Passage.Open && view == PlaneRefusedView ? Passage.Blocked : passage;
    }

    // 2607-264e: a horse or plane pays food once before the walk, which charges it again.
    private static Passage VehiclePassage(OverworldState state, byte view, ref StepEffects effects)
    {
        if (!Bcd.Subtract(state.PlayerBytes.AsSpan(PlayerOffsets.Food, FoodBytes), FoodPerStep))
        {
            if (state.AvatarTile == Horse)
            {
                effects |= StepEffects.HorseFootstepOnly; // 2557 has sounded; the plane reaches here without a sound.
            }

            return Passage.Died;
        }

        var passage = FootPassage(state, view, ref effects);
        return passage == Passage.Open && view == HitPointDamageView ? Passage.Blocked : passage;
    }

    private static Passage FootPassage(OverworldState state, byte view, ref StepEffects effects)
    {
        effects |= StepEffects.FootstepSound;
        if (!Bcd.Subtract(state.PlayerBytes.AsSpan(PlayerOffsets.Food, FoodBytes), FoodPerStep))
        {
            return Passage.Died;
        }

        if (view == EraGate.GateViewValue)
        {
            return Passage.Gate;
        }

        if (view is ShipOnlyView or FootRefusedView8)
        {
            return Passage.Blocked;
        }

        return PassableVehicleViews.Contains(view) || view < FirstRefusedView ? Passage.Open : Passage.Blocked;
    }

    private static StepResult Open(OverworldState state, StepEffects effects)
    {
        state.X &= WrapMask;
        state.Y &= WrapMask;
        return new StepResult(StepOutcome.Moved, effects);
    }

    private static StepResult Gate(OverworldState state, StepEffects effects)
    {
        var fault = EraGate.Step(state);
        return fault is null
            ? new StepResult(StepOutcome.SteppedThroughEraGate, effects | StepEffects.EraGateSound)
            : new StepResult(StepOutcome.Faulted, effects, fault);
    }

    private static StepResult Die(OverworldState state, StepEffects effects)
    {
        state.Die();
        return new StepResult(StepOutcome.Died, effects);
    }

    private static StepResult LeaveSubMap(OverworldState state)
    {
        var fault = TryReturnToWorld(state);
        return fault is null ? new StepResult(StepOutcome.LeftSubMap) : new StepResult(StepOutcome.Faulted, Fault: fault);
    }

    /// <summary>
    /// Back to the era's world map at the saved position (<c>2423-2473</c>; the same code for a tower or dungeon at <c>3844-38ad</c>): loads the map and monsters, then
    /// writes <c>PLAYER</c>, or on a planet stamps the parked rocket. On a fault nothing has changed.
    /// </summary>
    internal static OverworldFault? TryReturnToWorld(OverworldState state)
    {
        var loadFault = OverworldState.TryLoad(state.Store, state.Family, state.Era, 0, out var maps);
        if (loadFault is not null)
        {
            return loadFault;
        }

        byte leftMap = state.MapNumber;
        var leftMapData = state.Map;
        var leftMonsters = state.Monsters;
        state.MapNumber = 0;
        state.Map = maps!.Map;
        state.Monsters = maps.Monsters;
        var fault = state.Destination != 0 ? state.StampParkedRocket(requireFlag: false) : state.SavePlayerOnly();
        if (fault is not null)
        {
            state.MapNumber = leftMap;
            state.Map = leftMapData;
            state.Monsters = leftMonsters;
            return fault;
        }

        state.X = state.PlayerBytes[PlayerOffsets.SavedX];
        state.Y = state.PlayerBytes[PlayerOffsets.SavedY];
        return null;
    }
}
