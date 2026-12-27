using System.Security.Cryptography;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// Which eras share one tower or dungeon (U2-H3, #304). The explored-cell memory is kept once for each distinct layout, not once for each era: the dungeon files of the eras are
/// compared by content (never by file name) and the eras whose layouts are equal share the memory of the lowest era among them.
/// </summary>
/// <remarks>
/// The layout is the walls: for each of the first <see cref="DungeonMap.Size"/> bytes of the map file, the solid, door and hidden bits (<c>0xe0</c>) of a solid cell and zero for an open cell. What
/// the engine rewrites while the game is played (the monster nibble of a cell, a chest or marker taken, a ladder) is not part of it, so playing never moves a map to another memory.
/// </remarks>
public static class DungeonLayout
{
    private const byte WallBits = DungeonCell.Solid | DungeonCell.Door | DungeonCell.Hidden;

    /// <summary>The hash of a map file's layout, or null when the file is unreadable or holds fewer than <see cref="DungeonMap.Size"/> bytes.</summary>
    public static string? Hash(ReadOnlySpan<byte> file)
    {
        if (file.Length < DungeonMap.Size)
        {
            return null;
        }

        byte[] walls = new byte[DungeonMap.Size];
        for (int i = 0; i < walls.Length; i++)
        {
            walls[i] = (file[i] & DungeonCell.Solid) != 0 ? (byte)(file[i] & WallBits) : (byte)0;
        }

        return Convert.ToHexStringLower(SHA256.HashData(walls));
    }

    /// <summary>
    /// The era whose memory a map of <paramref name="era"/> uses: the lowest era whose layout equals this era's. An era whose layout is unknown (<c>null</c>) stands alone.
    /// </summary>
    /// <param name="hashes">The <see cref="Hash"/> of the map in each era, indexed by era.</param>
    /// <param name="era">The era being played.</param>
    /// <param name="shareAll">True for a map whose every readable era shares one memory whatever the layouts (the dungeon, owner ruling 2026-12-27): the lowest era with a readable file.</param>
    public static int CanonicalEra(IReadOnlyList<string?> hashes, int era, bool shareAll = false)
    {
        ArgumentNullException.ThrowIfNull(hashes);
        if (era < 0 || era >= hashes.Count || hashes[era] is not { } own)
        {
            return era;
        }

        for (int other = 0; other < era; other++)
        {
            if (shareAll ? hashes[other] is not null : hashes[other] == own)
            {
                return other;
            }
        }

        return era;
    }
}
