namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The initial encounter state and fixed tables of MONDAIN, ported from MONDAIN.EXE into source.</summary>
public sealed partial class MondainArena
{
    public const int Width = 19, Height = 9;
    public const int EndingWidth = 320, EndingHeight = 168;
    internal const byte Floor = 0, Wall = 1, Block = 5, Gem = 6, PlayerTile = 20;
    internal const int EndingSize = EndingWidth * EndingHeight / 8;
    private readonly byte[] _tiles;

    internal MondainArena(
        MondainPosition player,
        MondainPosition boss,
        short bossHealth,
        byte[] tiles,
        MondainForm form,
        bool active)
    {
        Player = player;
        Boss = boss;
        BossHealth = bossHealth;
        _tiles = tiles;
        Form = form;
        Active = active;
    }

    internal static MondainPosition GemPosition => new(14, 4);
    internal MondainPosition Player { get; }
    internal MondainPosition Boss { get; }
    internal short BossHealth { get; }
    internal MondainForm Form { get; }
    internal bool Active { get; }

    /// <summary>The arena as the executable's data segment starts it (entry 0000 establishes DS).</summary>
    public static MondainArena Original() => new(
        MondainData.StartPlayer,
        MondainData.StartBoss,
        MondainData.StartBossHealth,
        MondainData.StartTiles.ToArray(),
        (MondainForm)MondainData.StartForm,
        MondainData.StartActive != 0);

    internal byte[] CopyTiles() => [.. _tiles];

    internal static int WeaponRange(int weapon) => MondainData.WeaponRanges[weapon];

    internal static string? ItemName(MondainEquipment equipment, int index) => MondainText.Lookup(
        equipment switch
        {
            MondainEquipment.Weapon => MondainText.WeaponNames,
            MondainEquipment.Armour => MondainText.ArmourNames,
            MondainEquipment.Spell => MondainText.SpellNames,
            _ => throw new ArgumentOutOfRangeException(nameof(equipment))
        },
        index);

    /// <summary>The lower-case weapon name printed by the Attack echo (0a0d reads the table at DS:0df8).</summary>
    internal static string? WeaponShortName(int weapon) => MondainText.Lookup(MondainText.WeaponShortNames, weapon);

    /// <summary>The spell name printed by the Cast echo (0ed3 reads the table at DS:0f04).</summary>
    internal static string? SpellName(int spell) => MondainText.Lookup(MondainText.SpellNames, spell);

    /// <summary>The direction word printed after a direction prompt (DS:1dc8 indexed by the key code 1-4).</summary>
    internal static string? DirectionName(int code) => MondainText.Lookup(MondainText.DirectionNames, code);

    /// <summary>Expands the 320×168 NIF image into row-major 0/1 pixels using the mask table at DS:08bb.</summary>
    public static byte[]? DecodeEnding(ReadOnlySpan<byte> packed)
    {
        var masks = MondainData.EndingMasks;
        // 1e03 uses DS:08bb in sequence, not an assumed within-byte bit order.
        if (packed.Length < EndingSize)
        {
            return null;
        }

        byte[] pixels = new byte[EndingSize * 8];
        for (int i = 0; i < EndingSize; i++)
        {
            for (int bit = 0; bit < masks.Length; bit++)
            {
                pixels[i * 8 + bit] = (byte)((packed[i] & masks[bit]) == 0 ? 0 : 1);
            }
        }

        return pixels;
    }
}
