namespace WorldDomination.Ultima.One.Domain.Out;

internal static class OutItemNames
{
    internal static string Get(OutItemKind kind, int index)
    {
        var table = kind switch
        {
            OutItemKind.Weapon => OutData.WeaponNames,
            OutItemKind.Spell => OutData.SpellNames,
            OutItemKind.Armour => OutData.ArmourNames,
            OutItemKind.Vehicle => OutData.VehicleNames,
            OutItemKind.Gem => OutData.GemNames,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        if ((uint)index < OutInventory.Count(kind))
        {
            return table[index];
        }

        return FormattableString.Invariant($"{kind} {index}");
    }

    // 10c2 prints this lowercase table (DS:2804), not the Ready-menu names at DS:277e.
    internal static string ShortWeaponName(int index) => (uint)index < OutInventory.Count(OutItemKind.Weapon)
        ? OutData.ShortWeaponNames[index] : FormattableString.Invariant($"Weapon {index}");

    // 1769 and 13a8 print the spell's incantation from the pointer table at DS:2b56.
    internal static string Incantation(int spell) => (uint)spell < OutInventory.Count(OutItemKind.Spell)
        ? OutData.Incantations[spell] : string.Empty;

    // 1072 and 18fc print the aimed direction from the pointer table at DS:37d4 (1 West, 2 East, 3 North, 4 South).
    internal static string DirectionName(int direction) =>
        (uint)direction < OutData.DirectionNames.Count ? OutData.DirectionNames[direction] : string.Empty;
}
