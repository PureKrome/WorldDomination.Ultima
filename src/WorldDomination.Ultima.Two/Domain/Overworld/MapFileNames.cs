namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The map file names. <c>load_map_and_monsters</c> (<c>2290</c>) and the talk loader (<c>22d5</c>) write <c>'0' + [49]</c> and <c>'0' + [4a]</c> (a byte add,
/// <c>ADC AL,0x30</c>) over the two <c>FF</c> placeholders of the inline name, so era 2, map 0 reads <c>MAPX20</c>; the letter after the three-letter
/// prefix is the file family (<c>720b</c>). The save routine <c>22fd</c> uses the literal letter <c>X</c> and never patches it, and it is skipped
/// while a destination is set. Evidence: docs/ultima2/exe/ULTIMAII-data.md, "Related, but not in a gap".
/// </summary>
public static class MapFileNames
{
    private const byte DigitBase = 0x30;
    private const char EraLetter = 'X';
    private const char PlanetLetter = 'G';

    /// <summary>The name of the <c>PLAYER</c> file (inline text at <c>2480</c>, <c>2359</c> and others).</summary>
    public const string Player = "PLAYER";

    /// <summary>The names read when loading <paramref name="map"/> of <paramref name="era"/> (for a planet <paramref name="era"/> is the destination number).</summary>
    public static MapFileSet ForLoad(MapFileFamily family, byte era, byte map) => Build(LetterOf(family), era, map);

    /// <summary>The names written when saving (<c>22fd</c>): always the era family, whatever the loaders were patched to.</summary>
    public static MapFileSet ForSave(byte era, byte map) => Build(EraLetter, era, map);

    private static char LetterOf(MapFileFamily family) => family == MapFileFamily.Planet ? PlanetLetter : EraLetter;

    private static MapFileSet Build(char letter, byte era, byte map)
    {
        string suffix = $"{letter}{(char)(byte)(DigitBase + era)}{(char)(byte)(DigitBase + map)}";
        return new MapFileSet($"MAP{suffix}", $"MON{suffix}", $"TLK{suffix}");
    }
}
