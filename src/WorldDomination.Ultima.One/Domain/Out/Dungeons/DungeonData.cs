using System.Text;

namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed class DungeonData(OutExecutable executable)
{
    private const int SpritePointers = 0x2480, SpriteOrigins = 0x24bc;
    private const int MonsterNames = 0x3930;
    private const int ViewX = 0x3808, ViewY = 0x3814, BlockX = 0x3820, BlockY = 0x3840;
    internal const int BlockCount = 16;
    internal const int Chest = 11, Coffin = 25, Up = 26, Down = 27, Vertical = 28, Horizontal = 29;
    internal const byte PenUp = 0x7e, SpriteEnd = 0x7f;

    internal static DungeonData? Read(ReadOnlySpan<byte> bytes) =>
        OutExecutable.Read(bytes) is { } executable ? Read(executable) : null;

    internal static DungeonData? Read(OutExecutable executable)
    {
        var result = new DungeonData(executable);
        return result.ValidTables() ? result : null;
    }

    internal (int X, int Y) Block(int index) => (executable.Word(BlockX, index), executable.Word(BlockY, index));
    internal (int X, int Y) Inset(int depth) => (executable.Word(ViewX, depth), executable.Word(ViewY, depth));
    internal int SpriteOrigin(int index) => executable.Word(SpriteOrigins, index);
    internal ReadOnlySpan<byte> Sprite(int id) => executable.FromPointer(SpritePointers, id);

    private bool ValidTables()
    {
        for (int i = 0; i < BlockCount; i++)
        {
            if (Block(i) is not (>= 1 and <= 9, >= 1 and <= 9))
            {
                return false;
            }
        }

        for (int i = 0; i <= DungeonView.MaxDepth; i++)
        {
            if (Inset(i) is not (<= 144, <= 72) || (i < DungeonView.MaxDepth && SpriteOrigin(i) > 151))
            {
                return false;
            }
        }

        return ValidSprite(Chest) && ValidSprite(Coffin) && ValidSprite(Up)
            && ValidSprite(Down) && ValidSprite(Vertical) && ValidSprite(Horizontal);
    }

    internal string MonsterName(int type)
    {
        var bytes = executable.FromPointer(MonsterNames, type);
        int end = bytes[..Math.Min(bytes.Length, 41)].IndexOf((byte)0);
        return end > 0 ? Encoding.ASCII.GetString(bytes[..end]) : "Monster";
    }

    /// <summary>OUT 1000:3c31 print_monster_name: type 11 prints "Mimic" (DS:085d) instead of the table name.</summary>
    internal string PrintedName(int type) => type == Chest ? executable.TextAt(OutText.Mimic) : MonsterName(type);

    /// <summary>The NUL-terminated string at a data segment offset.</summary>
    internal string Text(int offset) => executable.TextAt(offset);

    internal OutExecutable Executable => executable;

    /// <summary>A weapon name from the pointer table at DS:277e.</summary>
    internal string WeaponName(int index) => executable.TextAt(executable.Word(OutText.WeaponNames, index));

    internal bool ValidSprite(int id)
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
