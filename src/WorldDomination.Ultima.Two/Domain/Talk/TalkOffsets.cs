namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>Record offsets (<c>DS</c> address minus <c>0x36</c>) the talk code uses. Evidence: docs/ultima2/exe/ULTIMAII-state.md and docs/ultima2/exe/ULTIMAII-talk.md.</summary>
internal static class TalkOffsets
{
    /// <summary>Sex (<c>[46]</c>): the typed letter <c>M</c> or <c>F</c>.</summary>
    public const int Sex = 0x10;

    /// <summary>Class (<c>[47]</c>): 0 fighter, 1 cleric, 2 wizard, 3 thief.</summary>
    public const int Class = 0x11;

    /// <summary>Charisma (<c>[4e]</c>), BCD.</summary>
    public const int Charisma = 0x18;

    /// <summary>Intelligence (<c>[50]</c>), BCD.</summary>
    public const int Intelligence = 0x1a;

    /// <summary>The hundreds byte of food (<c>[53]</c>).</summary>
    public const int FoodHundreds = 0x1d;

    /// <summary>The quest flag <c>[6c]</c> the <c>0x81</c> person in the castle of destination 9 sets.</summary>
    public const int QuestFlag = 0x36;

    /// <summary>Weapon count 0 (<c>[76]</c>); weapon <c>n</c> is at <c>+ n</c>.</summary>
    public const int Weapons = 0x40;

    /// <summary>Armour count 0 (<c>[96]</c>); armour <c>n</c> is at <c>+ n</c>.</summary>
    public const int Armour = 0x60;

    /// <summary>Spell charges 0 (<c>[b6]</c>); spell <c>n</c> is at <c>+ n</c>.</summary>
    public const int Spells = 0x80;
}
