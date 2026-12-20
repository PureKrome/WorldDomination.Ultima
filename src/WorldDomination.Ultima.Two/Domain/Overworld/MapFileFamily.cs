namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// Which family of map files is read: the time eras (<c>MAPX##</c>, <c>MONX##</c>, <c>TLKX##</c>) or the planets (<c>MAPG##</c>, <c>MONG##</c>,
/// <c>TLKG##</c>). <c>set_file_letter</c> (<c>720b</c>) rewrites the letter in the three loaders: <c>'X'</c> (<c>71f1</c>, returning from orbit)
/// or <c>'G'</c> (<c>722b</c>, arriving at a destination).
/// </summary>
public enum MapFileFamily
{
    /// <summary>The time eras, letter <c>'X'</c> (0x58).</summary>
    Era,

    /// <summary>The planets, letter <c>'G'</c> (0x47).</summary>
    Planet
}
