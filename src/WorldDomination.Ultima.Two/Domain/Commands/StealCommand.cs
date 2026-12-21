using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>S</c>teal command (<c>cmd_S_steal</c>, <c>3f25-404c</c>) in a village or town (maps 1 and 2; other maps always end in <c>NO LUCK!</c> after the tile checks). After the direction (<c>2362</c>) and a new line
/// the cell beside the player must be a sign-bit tile or the counter <c>0x7c</c> (<c>3f54-3f5b</c>) and the cell behind it the shopkeeper <c>0x68</c> (<c>3f66-3f79</c>), as for the shops. Then luck decides
/// (<c>3f98-3fb0</c>): a thief (class 3) skips the first roll; every other class needs a first random byte without bit 7, and everyone needs a second one; a monster array 5 byte of slot 0 equal to 1 (the
/// guards are hostile) also fails. The map position picks the loot (<c>3fb2-3ff9</c>): a village gives <c>STEAL FOOD!</c> only for x of 32 or more and y below 32, adding one to the food hundreds <c>[53]</c>; a town with y
/// below 32 gives <c>STEAL ARMOUR!</c> for x of 32 or more (armour 1 to 4, <c>random and 3</c> plus one, <c>[96 + n]</c>) and <c>STEAL WEAPONS!</c> below that (weapon 1 to 8, <c>random and 7</c> plus one, <c>[76 + n]</c>).
/// Every other case prints <c>NO LUCK!</c>, then a random byte and 7 of 0 provokes the guards (<c>113a</c>, villages and towns only): array 5 of slots 0-7 and the slot in <c>[20]</c> become 1. In the original <c>[20]</c>
/// is whatever the direction poll <c>2362</c> left in it: the high byte of its empty-poll counter, so the slot depends on how long the key took. The port takes that byte from the host
/// (<c>pollCountHigh</c>) and writes the hostile flag only inside the 0x100-byte monster block (D30; a higher slot would write into other variables of the program). Every added count is a decimal add that wraps at 99
/// (bugs row 20, <c>OriginalBugs.FixFoundCounterWrap</c>). Evidence: docs/exe/ULTIMAII-commands.md.
/// </summary>
public static class StealCommand
{
    /// <summary>The text at <c>3f28</c>.</summary>
    public const string Prompt = "STEAL DIRECT-";

    /// <summary>The text at <c>3f81</c>.</summary>
    public const string NoLuck = "NO LUCK!";

    /// <summary>The text at <c>3fe0</c>.</summary>
    public const string Food = "STEAL FOOD!";

    /// <summary>The text at <c>3ffd</c>.</summary>
    public const string ArmourText = "STEAL ARMOUR!";

    /// <summary>The text at <c>4028</c>.</summary>
    public const string WeaponsText = "STEAL WEAPONS!";

    private const byte CounterTile = 0x7c;
    private const byte ShopkeeperTile = 0x68;
    private const byte SignBit = 0x80;
    private const byte ThiefClass = 3;
    private const byte HostileMode = 1;
    private const byte VillageMap = 1;
    private const byte TownMap = 2;
    private const byte QuadrantSize = 0x20;
    private const int ModeArray = 5;
    private const int HostileGuards = 8;
    private const int ClassOffset = 0x11;
    private const int ArmourMask = 3;
    private const int WeaponMask = 7;
    private const int HostileChanceMask = 7;

    /// <summary>Steals towards <paramref name="direction"/> (the key <c>2362</c> read); <paramref name="pollCountHigh"/> is <c>[20]</c> as <c>2362</c> left it.</summary>
    public static CommandResult Run(OverworldState state, Direction direction, IRandomByte random, byte pollCountHigh = 0, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)3);
        OriginalBugs rules = bugs ?? OriginalBugs.Faithful;
        string echo = Prompt + DirectionStep.Word(direction) + "\n";
        (int dx, int dy) = DirectionStep.Of(direction);
        byte frontX = (byte)(state.X + dx);
        byte frontY = (byte)(state.Y + dy);
        byte behindX = (byte)(frontX + dx);
        byte behindY = (byte)(frontY + dy);
        if (!WorldMap.Contains(frontX, frontY))
        {
            return new CommandResult(echo, CommandEnd.OutsideMap);
        }

        byte front = state.Map.TileAt(frontX, frontY);
        if (front is >= SignBit or CounterTile)
        {
            if (!WorldMap.Contains(behindX, behindY))
            {
                return new CommandResult(echo, CommandEnd.OutsideMap);
            }

            if (state.Map.TileAt(behindX, behindY) == ShopkeeperTile)
            {
                return Attempt(state, echo, random, pollCountHigh, rules);
            }
        }

        return Fail(state, echo, random, pollCountHigh);
    }

    // 3f98-4049: the luck rolls, the map position and the loot.
    private static CommandResult Attempt(OverworldState state, string echo, IRandomByte random, byte pollCountHigh, OriginalBugs rules)
    {
        byte[] record = state.PlayerBytes;
        if (record[ClassOffset] != ThiefClass && (random.Next() & SignBit) != 0)
        {
            return Fail(state, echo, random, pollCountHigh);
        }

        if ((random.Next() & SignBit) != 0 || state.Monsters[ModeArray, 0] == HostileMode)
        {
            return Fail(state, echo, random, pollCountHigh);
        }

        if (state.Y >= QuadrantSize)
        {
            return Fail(state, echo, random, pollCountHigh);
        }

        if (state.MapNumber == VillageMap)
        {
            if (state.X < QuadrantSize)
            {
                return Fail(state, echo, random, pollCountHigh);
            }

            record[CommandOffsets.FoodHundreds] = FoundCounter.Increment(record[CommandOffsets.FoodHundreds], rules.FixFoundCounterWrap);
            return new CommandResult(echo + Food, CommandEnd.Completed);
        }

        if (state.MapNumber != TownMap)
        {
            return Fail(state, echo, random, pollCountHigh);
        }

        if (state.X >= QuadrantSize)
        {
            int armour = (random.Next() & ArmourMask) + 1;
            record[CommandOffsets.Armour + armour] = FoundCounter.Increment(record[CommandOffsets.Armour + armour], rules.FixFoundCounterWrap);
            return new CommandResult(echo + ArmourText, CommandEnd.Completed);
        }

        int weapon = (random.Next() & WeaponMask) + 1;
        record[CommandOffsets.Weapons + weapon] = FoundCounter.Increment(record[CommandOffsets.Weapons + weapon], rules.FixFoundCounterWrap);
        return new CommandResult(echo + WeaponsText, CommandEnd.Completed);
    }

    // 3f7e-3f95: NO LUCK!, then one chance in eight that the guards turn hostile (113a).
    private static CommandResult Fail(OverworldState state, string echo, IRandomByte random, byte pollCountHigh)
    {
        if ((random.Next() & HostileChanceMask) == 0)
        {
            ProvokeGuards(state, pollCountHigh);
        }

        return new CommandResult(echo + NoLuck, CommandEnd.Completed);
    }

    // 113a-115d: nothing on the world map; otherwise slots 0-7 of array 5 and the slot [20] become hostile.
    private static void ProvokeGuards(OverworldState state, byte pollCountHigh)
    {
        if (state.MapNumber == 0)
        {
            return;
        }

        for (int slot = 0; slot < HostileGuards; slot++)
        {
            state.Monsters[ModeArray, slot] = HostileMode;
        }

        // [DI + 0x1d7] with DI up to 255 runs through arrays 5, 6 and 7; a slot past the block would write other program variables and is refused (D30).
        int flat = (ModeArray * MonsterBlock.SlotCount) + pollCountHigh;
        if (flat < MonsterBlock.Size)
        {
            state.Monsters[flat / MonsterBlock.SlotCount, flat % MonsterBlock.SlotCount] = HostileMode;
        }
    }
}
