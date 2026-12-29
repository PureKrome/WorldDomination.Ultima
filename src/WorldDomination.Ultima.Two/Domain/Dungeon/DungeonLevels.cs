using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// <c>D</c>escend (<c>334d-3388</c>) and <c>K</c>limb (<c>37f1-3841</c>). <c>D</c> needs bit 5 of the player's cell and <c>K</c> bit 4. In a dungeon <c>D</c> goes to the next
/// level and <c>K</c> to the one before; a tower is counted from the ground, so the two swap. Going before level 0 leaves to the world (<c>3844</c>). Evidence:
/// docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class DungeonLevels
{
    /// <summary>The text at <c>3350</c>.</summary>
    public const string DescendText = "DESCEND";

    /// <summary>The text at <c>37f4</c>.</summary>
    public const string KlimbText = "KLIMB";

    /// <summary>The text at <c>3366</c> and <c>3808</c>.</summary>
    public const string What = "-WHAT?";

    /// <summary>The text at <c>382d</c>; two digits of the level follow.</summary>
    public const string ToLevel = "\nTO LEVEL ";

    private const byte TowerMap = 4;

    /// <summary>What <c>382a-3841</c> prints after <c>D</c>, <c>K</c> and the ladder spells: the new level in two digits.</summary>
    public static string LevelText(int level) => $"{ToLevel}{level:00}";

    /// <summary>The <c>D</c> command. A refusal beeps.</summary>
    public static LevelChangeResult Descend(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return HasLadder(state, static flags => flags.HereHasLadderDown)
            ? Move(state, DescendText, state.MapNumber == TowerMap ? -1 : 1)
            : new LevelChangeResult(DescendText + What, CommandEnd.Beeped, LevelChangeOutcome.NoLadder);
    }

    /// <summary>The <c>K</c> command. A refusal does not beep (<c>380f</c> goes to <c>0a33</c>).</summary>
    public static LevelChangeResult Klimb(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return HasLadder(state, static flags => flags.HereHasLadderUp)
            ? Move(state, KlimbText, state.MapNumber == TowerMap ? 1 : -1)
            : new LevelChangeResult(KlimbText + What, CommandEnd.Completed, LevelChangeOutcome.NoLadder);
    }

    private static bool HasLadder(OverworldState state, Func<DungeonFlags, bool> ladder) =>
        state.MapNumber >= MapLimits.FirstTowerMap && ladder(DungeonFlags.Read(DungeonState.Cells(state), DungeonState.Viewpoint(state)));

    private static LevelChangeResult Move(OverworldState state, string text, int step)
    {
        int level = state.DungeonLevel + step;
        if (level < 0)
        {
            var fault = StepRules.TryReturnToWorld(state);
            return fault is null
                ? new LevelChangeResult(text, CommandEnd.Completed, LevelChangeOutcome.Left)
                : new LevelChangeResult(text, CommandEnd.Completed, LevelChangeOutcome.Faulted, fault);
        }

        if (level >= DungeonMap.LevelCount)
        {
            return new LevelChangeResult(text, CommandEnd.Completed, LevelChangeOutcome.Refused);
        }

        state.DungeonLevel = (byte)level;
        return new LevelChangeResult(text + LevelText(level), CommandEnd.Completed, LevelChangeOutcome.Changed);
    }
}
