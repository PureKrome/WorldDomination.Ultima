using System.Text;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutItemNames(OutExecutable executable)
{
    internal string Get(OutItemKind kind, int index)
    {
        int table = kind switch
        {
            OutItemKind.Weapon => 0x277e,
            OutItemKind.Spell => 0x2910,
            OutItemKind.Armour => 0x2968,
            OutItemKind.Vehicle => 0x29ae,
            OutItemKind.Gem => 0x29e4,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        if ((uint)index < OutInventory.Count(kind))
        {
            if (Read(table, index) is { } name)
            {
                return name;
            }
        }

        return FormattableString.Invariant($"{kind} {index}");
    }

    // 10c2 prints this lowercase table (DS:2804), not the Ready-menu names at DS:277e.
    internal string ShortWeaponName(int index) => (uint)index < OutInventory.Count(OutItemKind.Weapon) && Read(0x2804, index) is { } name
        ? name : FormattableString.Invariant($"Weapon {index}");

    // 1769 and 13a8 print the spell's incantation from the pointer table at DS:2b56.
    internal string Incantation(int spell) => (uint)spell < OutInventory.Count(OutItemKind.Spell) && Read(0x2b56, spell) is { } text
        ? text : string.Empty;

    // 1072 and 18fc print the aimed direction from the pointer table at DS:37d4 (1 West, 2 East, 3 North, 4 South).
    internal string DirectionName(int direction) => Read(0x37d4, direction) ?? string.Empty;

    internal string Identity(OutRecord record)
    {
        string? race = (uint)record.Race < 4 ? Read(0x283c, record.Race) : null;
        string? role = (uint)record.Class < 4 ? Read(0x2860, record.Class) : null;
        return $"{(record.IsFemale ? "Female" : "Male")} {race} {role}".TrimEnd();
    }

    private string? Read(int table, int index)
    {
        var bytes = executable.FromPointer(table, index);
        int end = bytes[..Math.Min(bytes.Length, 27)].IndexOf((byte)0);
        return end > 0 ? Encoding.ASCII.GetString(bytes[..end]) : null;
    }
}
