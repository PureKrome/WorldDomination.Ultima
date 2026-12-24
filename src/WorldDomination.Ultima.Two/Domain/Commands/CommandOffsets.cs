namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>File offsets (<c>DS</c> address minus <c>0x36</c>) in the <c>PLAYER</c> record of the fields the commands use (docs/exe/ULTIMAII-state.md, "Record layout").</summary>
internal static class CommandOffsets
{
    /// <summary>Strength (<c>[4b]</c>), the first of the six attributes; the others follow (agility <c>[4c]</c> ... intelligence <c>[50]</c>).</summary>
    public const int Strength = 0x15;

    /// <summary>Agility (<c>[4c]</c>).</summary>
    public const int Agility = 0x16;

    /// <summary>The number of attributes (strength, agility, stamina, charisma, wisdom, intelligence).</summary>
    public const int AttributeCount = 6;

    /// <summary>Food hundreds (<c>[53]</c>).</summary>
    public const int FoodHundreds = 0x1d;

    /// <summary>The last key the main loop read (<c>[5d]</c>).</summary>
    public const int LastKey = 0x27;

    /// <summary>The gold high byte (<c>[58]</c>).</summary>
    public const int Gold = 0x22;

    /// <summary>The readied weapon, 0-9 (<c>[61]</c>).</summary>
    public const int ReadiedWeapon = 0x2b;

    /// <summary>The worn armour, 0-6 (<c>[62]</c>).</summary>
    public const int WornArmour = 0x2c;

    /// <summary>Torches (<c>[64]</c>), BCD.</summary>
    public const int Torches = 0x2e;

    /// <summary>Keys (<c>[65]</c>), BCD.</summary>
    public const int Keys = 0x2f;

    /// <summary>The quest flag (<c>[6c]</c>).</summary>
    public const int QuestFlag = 0x36;

    /// <summary>Weapon count 0 (<c>[76]</c>); weapon <c>n</c> is at <c>+ n</c>.</summary>
    public const int Weapons = 0x40;

    /// <summary>Armour count 0 (<c>[96]</c>); armour <c>n</c> is at <c>+ n</c>.</summary>
    public const int Armour = 0x60;

    /// <summary>Item 0 (<c>[d6]</c>, the ring); item <c>n</c> is at <c>+ n</c>.</summary>
    public const int Items = 0xa0;

    /// <summary>The ring (item 0, <c>[d6]</c>).</summary>
    public const int Ring = Items;

    /// <summary>The helm (item 5, <c>[db]</c>).</summary>
    public const int Helm = Items + 5;

    /// <summary>The ankh (item 7, <c>[dd]</c>).</summary>
    public const int Ankh = Items + 7;

    /// <summary>Item 9 (<c>[df]</c>), the one <c>B</c>oard asks for before a plane (the item table names item 9 SKULL KEY).</summary>
    public const int PlaneItem = Items + 9;

    /// <summary>Item 12 (<c>[e2]</c>), the one <c>B</c>oard asks for before a frigate (the item table names item 12 BLUE TASSLE).</summary>
    public const int FrigateItem = Items + 12;
}
