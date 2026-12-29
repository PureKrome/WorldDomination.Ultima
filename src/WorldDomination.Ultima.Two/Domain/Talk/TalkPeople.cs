using System.Globalization;

namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// The names the conversation log (U2-H4, #269) gives the people of <c>T</c>alk. The game has no names for them (docs/ultima2/exe/ULTIMAII-talk.md): a person on the map is told apart by the
/// tile of its monster slot (<c>cmd_T_transact</c>, <c>4050-42f1</c>), and a person of the map's talk file by the number of its string.
/// </summary>
public static class TalkPeople
{
    /// <summary>The hit-point priest (tile <c>0x6c</c>), who asks for 50 gold and raises the hit points.</summary>
    public const string HitPointPriest = "HIT-POINT PRIEST";

    /// <summary>The clue seller (north-west outside towns), who sells a clue for the hundreds of gold paid; the player knows the person as the oracle.</summary>
    public const string ClueSeller = "ORACLE";

    private const byte GuardTile = 0x60;
    private const byte JesterTile = 0x64;
    private const byte MerchantTile = 0x68;
    private const byte FighterTile = 0xf0;
    private const byte ClericTile = 0xf4;
    private const byte WizardTile = 0xf8;
    private const byte ThiefTile = 0xfc;

    /// <summary>The person of a talk-file string: <c>PERSON n</c> with <c>n</c> the string number (1 is the first).</summary>
    /// <param name="number">The string number.</param>
    public static string TalkFilePerson(int number) => string.Create(CultureInfo.InvariantCulture, $"PERSON {number}");

    /// <summary>The role of a person's tile: GUARD, JESTER, MERCHANT, FIGHTER, CLERIC, WIZARD or THIEF; null for any other tile.</summary>
    /// <param name="tile">The tile of the monster slot.</param>
    public static string? Role(byte tile) => tile switch
    {
        GuardTile => "GUARD",
        JesterTile => "JESTER",
        MerchantTile => "MERCHANT",
        FighterTile => "FIGHTER",
        ClericTile => "CLERIC",
        WizardTile => "WIZARD",
        ThiefTile => "THIEF",
        _ => null
    };
}
