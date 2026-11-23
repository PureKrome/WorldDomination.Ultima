namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>The dungeon tables of OUT.EXE, ported into <see cref="OutData"/> (decision U1-16).</summary>
internal static class DungeonData
{
    internal const int BlockCount = 16;
    internal const int Chest = 11, Coffin = 25, Up = 26, Down = 27, Vertical = 28, Horizontal = 29;
    internal const byte PenUp = 0x7e, SpriteEnd = 0x7f;

    internal static (int X, int Y) Block(int index) => (OutData.DungeonBlockX[index], OutData.DungeonBlockY[index]);
    internal static (int X, int Y) Inset(int depth) => (OutData.DungeonViewX[depth], OutData.DungeonViewY[depth]);
    internal static int SpriteOrigin(int index) => OutData.DungeonSpriteOrigins[index];

    /// <summary>The strokes of a sprite from the DS:2480 pointer table, up to the end of the sprite data.</summary>
    internal static ReadOnlySpan<byte> Sprite(int id) => OutData.DungeonSprites[OutData.DungeonSpriteStarts[id]..];

    /// <summary>The DS:3930 name of a dungeon monster type; "Monster" where the table holds no string.</summary>
    internal static string MonsterName(int type) =>
        (uint)type < OutData.DungeonMonsterNames.Count ? OutData.DungeonMonsterNames[type] : "Monster";

    /// <summary>OUT 1000:3c31 print_monster_name: type 11 prints "Mimic" (DS:085d) instead of the table name.</summary>
    internal static string PrintedName(int type) => type == Chest ? OutText.Mimic : MonsterName(type);

    /// <summary>A weapon name from the pointer table at DS:277e.</summary>
    internal static string WeaponName(int index) => OutData.WeaponNames[index];

    /// <summary>Whether a sprite starts with a pen move and ends; sprite 20 (DS:22e4) is only the end marker.</summary>
    internal static bool ValidSprite(int id)
    {
        var bytes = Sprite(id);
        if (bytes.IsEmpty || bytes[0] != PenUp)
        {
            return false;
        }

        for (int i = 0; i < bytes.Length;)
        {
            if (bytes[i] == SpriteEnd)
            {
                return true;
            }

            i += bytes[i] == PenUp ? 3 : 2;
        }

        return false;
    }
}
