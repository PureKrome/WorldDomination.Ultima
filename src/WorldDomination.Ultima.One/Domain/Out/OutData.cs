namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The OUT.EXE tables the port uses, ported verbatim into source (decision U1-16): names, coordinates, rule tables,
/// dungeon geometry and sprites, and the skull bitmap. Each table keeps its data segment offset.
/// </summary>
internal static partial class OutData
{
    internal const int FirstCastle = 33, FirstLandmark = 41, FirstDungeon = 49, LastLocation = 84;
    internal const int SkullRows = 95, SkullWords = 4;

    /// <summary>The first location (1 to 84) whose DS:18c8/191c coordinates match; zero when none does.</summary>
    internal static int LocationAt((int X, int Y) point)
    {
        for (int i = 0; i < LastLocation; i++)
        {
            if (LocationX[i] == point.X && LocationY[i] == point.Y)
            {
                return i + 1;
            }
        }

        return 0;
    }

    /// <summary>The continent suffix ("of Lord British"), indexed by continent_of.</summary>
    internal static string? ContinentName(int continent) =>
        (uint)continent < ContinentNames.Count ? ContinentNames[continent] : null;

    /// <summary>Overworld monster name for tiles 19–48, as looked up by OUT 1000:0742.</summary>
    internal static string? MonsterName(int tile) =>
        tile is >= 19 and <= 48 ? OverworldMonsterNames[(tile - 19) / 2] : null;
}
