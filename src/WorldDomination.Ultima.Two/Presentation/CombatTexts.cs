using System.Globalization;
using WorldDomination.Ultima.Two.Domain.Combat;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The inline texts the original prints for combat (addresses in docs/ultima2/exe/ULTIMAII-combat.md, "Verified texts"). A new line is <c>\n</c>; where the string ends the way the next
/// print starts is exactly as the bytes in the EXE have it.
/// </summary>
public static class CombatTexts
{
    /// <summary>The text for something a monster did during its turn (<c>0e70-0ff5</c>); empty when the original prints nothing (a new monster).</summary>
    public static string MonsterTurn(CombatEvent e) => e.Kind switch
    {
        CombatEventKind.SpecialAttack => SpecialAttack(e.Tile),

        // The attack's line is printed before the protective item is tested (0e70 then 0e8d-0e9b and its three siblings), so both show.
        CombatEventKind.SpecialResisted => SpecialAttack(e.Tile) + Saved(e.Tile),
        CombatEventKind.ItemStolen => "A THIEF STOLE SOMETHING!\n",
        CombatEventKind.MinaxStrike => "MINAX CRIES: DIE FOOL!\n",
        _ => string.Empty
    };

    /// <summary>The text after <c>ATTACK--</c> and its direction (<c>2bad-2e09</c>).</summary>
    public static string Attack(CombatEvent e) => e.Kind switch
    {
        CombatEventKind.AttackRefused => "PARALIZED!",
        CombatEventKind.MonsterHit => Hit,
        CombatEventKind.MinaxKilled => Hit,
        CombatEventKind.MonsterKilled => Hit + Killed(e),
        _ => Shared(e)
    };

    /// <summary>The text after <c>ATTACK--</c> in a tower or dungeon (<c>2e8e</c>, <c>2f64</c>): no direction, and one exclamation mark.</summary>
    public static string DungeonAttack(CombatEvent e) => e.Kind switch
    {
        CombatEventKind.MonsterKilled => "HIT!" + Killed(e),
        CombatEventKind.MonsterHit => "HIT!",
        _ => "MISS"
    };

    /// <summary>The line of a kill and its reward: <c>2da2-2dff</c> on the world map, <c>2f02-2f49</c> in a tower or dungeon.</summary>
    public static string Killed(CombatEvent e) =>
        "\nKILLED--GOLD+" + Bcd(e.Value) + "--EXP.+" + Bcd(e.Experience);

    /// <summary>The text of F)ire: its shot jumps past <c>--HIT!!!</c> (<c>3619</c> to <c>2c19</c>), so a hit that does not kill prints nothing.</summary>
    public static string Fire(CombatEvent e) => e.Kind == CombatEventKind.MonsterKilled ? Killed(e) : Shared(e);

    private const string Hit = "--HIT!!!";

    // The monster tiles with a special attack of their own (0e70); any other special puts the player to sleep.
    private const byte LegsAttackTile = 0x34;
    private const byte ArmsAttackTile = 0x38;
    private const byte MissileAttackTile = 0xf8;

    private static string Shared(CombatEvent e) => e.Kind switch
    {
        CombatEventKind.MinaxDisplaced => "\nSHE'S GONE!!!",
        CombatEventKind.PlayerMissed => "--MISS",
        _ => string.Empty
    };

    // print_bcd_byte (53b5) writes both nibbles as digits.
    private static string Bcd(byte value) => value.ToString("x2", CultureInfo.InvariantCulture);

    private static string SpecialAttack(byte tile) => tile switch
    {
        LegsAttackTile => "LEGS PARALIZED!\n",
        ArmsAttackTile => "ARMS PARALIZED!\n",
        MissileAttackTile => "MAGIC MISSILE!\n",
        _ => "SLEEP SPELL!\n"
    };

    private static string Saved(byte tile) => tile switch
    {
        LegsAttackTile => "SAVED BY MAGICAL BOOTS!\n",
        ArmsAttackTile => "SAVED BY MAGICAL CLOAK\n",
        _ => "SAVED BY IDOL!\n"
    };
}
