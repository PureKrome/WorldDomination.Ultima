using System.Text;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What <c>B</c>oard stepped onto; the names are the ones the original prints.</summary>
public enum BoardedVehicle
{
    /// <summary>Terrain <c>0x22</c>; avatar tile <c>0x22</c>; printed <c>HORSE</c> (<c>2fd9</c>). No item is needed.</summary>
    Horse,

    /// <summary>Terrain <c>0x24</c>; avatar tile <c>0x24</c>; printed <c>FRIGATE</c> (<c>303c</c>). Needs item 12 (<c>[e2]</c>).</summary>
    Frigate,

    /// <summary>Terrain <c>0x26</c>; avatar tile <c>0x26</c>; printed <c>PLANE</c> (<c>308c</c>). Needs item 9 (<c>[df]</c>).</summary>
    Plane,

    /// <summary>Terrain <c>0x28</c>; avatar tile <c>0x28</c>; printed <c>ROCKET</c> (<c>30ad</c>). Needs the ankh (<c>[dd]</c>).</summary>
    Rocket
}

/// <summary>What <c>B</c>oard did.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Vehicle">The vehicle the avatar boarded, or null when it did not.</param>
public sealed record BoardResult(string Text, CommandEnd End, BoardedVehicle? Vehicle) : CommandResult(Text, End);

/// <summary>
/// The <c>B</c>oard command (<c>cmd_B_board</c>, <c>2f6f-30f4</c>). It works only on foot (<c>[13]</c> at or above <c>0x78</c>, <c>2f97-2f9c</c>) and below the tower level (<c>[4a]</c> under 4, <c>2f78-2f7d</c>); otherwise it prints
/// <c>THINK AGAIN</c> and the player's name and beeps (<c>2f7f-2f93</c>). The terrain value of the player's cell <c>[14]</c> picks the vehicle (<c>2fad-2fbe</c>); any other terrain prints <c>WHAT?</c> and beeps. Boarding
/// puts the vehicle tile in <c>[13]</c> and replaces the cell: tile 8 for the horse, plane and rocket (<c>2fe0-2fec</c>, <c>3093-309f</c>, <c>30f5-3101</c>), tile 0 (water) for the frigate (<c>3045-304f</c>). The frigate,
/// the plane and the rocket need an item (<c>2ff7</c>, <c>305a</c>, <c>30b5</c>); without it a text and the beep follow (the rocket prints <c>ROCKET</c> first, then <c>YOU MUST HAVE AN ANKH!</c>). The parked-rocket flag
/// <c>[69]</c> is not touched. Evidence: docs/exe/ULTIMAII-commands.md.
/// <para>
/// Blocker (overworld doc, blocker 1): avatar <c>0x22</c> is called <c>VehicleAvatar22</c> because no text tied it to a name. This handler prints <c>HORSE</c> when it boards terrain <c>0x22</c>, which is
/// direct evidence for the name; the port keeps the overworld name until the owner confirms the rename (docs/decisions.md).
/// </para>
/// </summary>
public static class BoardCommand
{
    /// <summary>The text at <c>2f72</c>.</summary>
    public const string Prompt = "BOARD";

    /// <summary>The text at <c>2f82</c> (the player's name follows).</summary>
    public const string ThinkAgain = "\nTHINK AGAIN ";

    /// <summary>The text at <c>2fc3</c>.</summary>
    public const string What = " WHAT?";

    /// <summary>The text at <c>2fd9</c>.</summary>
    public const string HorseText = " HORSE";

    /// <summary>The text at <c>3001</c>.</summary>
    public const string CrewRefuses = " SHIP\nTHE CREW OF THIS SHIP\nWILL NOT LET YOU BOARD!";

    /// <summary>The text at <c>303c</c>.</summary>
    public const string FrigateText = " FRIGATE";

    /// <summary>The text at <c>3064</c>.</summary>
    public const string PlaneRefuses = " PLANE\nSTRANGE YOU CAN'T GET IN!";

    /// <summary>The text at <c>308c</c>.</summary>
    public const string PlaneText = " PLANE";

    /// <summary>The text at <c>30ad</c>.</summary>
    public const string RocketText = " ROCKET";

    /// <summary>The text at <c>30bf</c>.</summary>
    public const string AnkhRequired = "\nA METALIC VOICE COMMANDS:\nYOU MUST HAVE AN ANKH!";

    private const byte HorseTerrain = 0x22;
    private const byte FrigateTerrain = 0x24;
    private const byte PlaneTerrain = 0x26;
    private const byte RocketTerrain = 0x28;
    private const byte LandTile = 8;
    private const byte WaterTile = 0;

    /// <summary>Runs the command.</summary>
    public static BoardResult Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.MapNumber >= MapLimits.FirstTowerMap || state.AvatarTile < OverworldState.OnFootAvatarBase)
        {
            return new BoardResult(ThinkAgainText(state), CommandEnd.Beeped, null);
        }

        if (!WorldMap.Contains(state.X, state.Y))
        {
            return new BoardResult(Prompt, CommandEnd.OutsideMap, null);
        }

        byte[] record = state.PlayerBytes;
        return state.TerrainUnderPlayer switch
        {
            HorseTerrain => Board(state, HorseText, LandTile, HorseTerrain, BoardedVehicle.Horse),
            FrigateTerrain => record[CommandOffsets.FrigateItem] == 0
                ? new BoardResult(Prompt + CrewRefuses, CommandEnd.Beeped, null)
                : Board(state, FrigateText, WaterTile, FrigateTerrain, BoardedVehicle.Frigate),
            PlaneTerrain => record[CommandOffsets.PlaneItem] == 0
                ? new BoardResult(Prompt + PlaneRefuses, CommandEnd.Beeped, null)
                : Board(state, PlaneText, LandTile, PlaneTerrain, BoardedVehicle.Plane),
            RocketTerrain => record[CommandOffsets.Ankh] == 0
                ? new BoardResult(Prompt + RocketText + AnkhRequired, CommandEnd.Beeped, null)
                : Board(state, RocketText, LandTile, RocketTerrain, BoardedVehicle.Rocket),
            _ => new BoardResult(Prompt + What, CommandEnd.Beeped, null)
        };
    }

    private static string ThinkAgainText(OverworldState state)
    {
        // 2f90: print_player_name (507a) prints the record's name up to the first NUL.
        byte[] record = state.PlayerBytes;
        int length = Array.IndexOf(record, (byte)0, 0, Saves.PlayerRecord.NameLength);
        string name = Encoding.ASCII.GetString(record, 0, length < 0 ? Saves.PlayerRecord.NameLength : length);
        return Prompt + ThinkAgain + name;
    }

    private static BoardResult Board(OverworldState state, string text, byte leftTile, byte avatar, BoardedVehicle vehicle)
    {
        state.Map.SetTile(state.X, state.Y, leftTile);
        state.AvatarTile = avatar;
        return new BoardResult(Prompt + text, CommandEnd.Completed, vehicle);
    }
}
