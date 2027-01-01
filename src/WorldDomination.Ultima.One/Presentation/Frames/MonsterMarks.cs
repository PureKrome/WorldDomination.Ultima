namespace WorldDomination.Ultima.One.Presentation.Frames;

/// <summary>
/// The letter and colour that mark each dungeon monster type on the map when it reveals hidden things (host-only, D3). The letter comes
/// from the game's name for the type (DS:3930, or "Mimic" for type 11); names that share a first letter use another letter of the name
/// or its lower case, so every type has its own letter. The colours are EGA colours chosen to read on the dark map floor.
/// </summary>
internal static class MonsterMarks
{
    private static readonly (char Letter, int Color)[] Marks =
    [
        ('R', 0x55ff55), // Ranger.
        ('K', 0xffffff), // Skeleton (S is the secret door).
        ('T', 0xff55ff), // Thief.
        ('r', 0xffaa55), // Giant rat.
        ('B', 0xaaaaaa), // Bat.
        ('s', 0xff5555), // Spider.
        ('V', 0x55ff55), // Viper.
        ('O', 0x55ffff), // Orc.
        ('C', 0xff5555), // Cyclops.
        ('G', 0x55ffff), // Gelatinous cube.
        ('E', 0xffaa55), // Ettin.
        ('M', 0xffaa55), // Mimic (the chest type).
        ('l', 0x55ff55), // Lizard man.
        ('m', 0xff5555), // Minatour.
        ('c', 0x55ff55), // Carrion creeper.
        ('t', 0x55ff55), // Tangler.
        ('g', 0xff55ff), // Gremlin.
        ('W', 0x55ffff), // Wandering eyes.
        ('w', 0xaaaaaa), // Wraith.
        ('L', 0xff55ff), // Lich.
        ('I', 0xaaaaaa), // Invisible seeker.
        ('P', 0xff55ff), // Mind whipper.
        ('Z', 0xffaa55), // Zorn.
        ('D', 0xff5555), // Daemon.
        ('b', 0xff5555) // Balron.
    ];

    /// <summary>The mark of a monster type; an unknown type is a white question mark.</summary>
    /// <param name="type">The DS:3930 table index.</param>
    /// <returns>The letter and its colour.</returns>
    internal static (char Letter, int Color) For(int type) => (uint)type < (uint)Marks.Length ? Marks[type] : ('?', 0xffffff);
}
