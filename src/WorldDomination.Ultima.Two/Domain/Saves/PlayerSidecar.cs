using System.Text.Json;
using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// The companion file <c>PLAYER.json</c> beside <c>PLAYER</c> (decision U2-H1, port only): data the 0x180-byte original file has no room for. It holds the five periods the
/// player knows, the world-map cells seen in each era, the tower and dungeon cells seen per map and level, the secret doors known and the east walls seen per map and level, and the conversations heard. Other top-level sections are kept
/// verbatim on rewrite. This type only holds and (de)serialises the data; the features that fill and show it are separate.
/// </summary>
/// <remarks>
/// Identity is the character name alone (Ultima II has no seed word). A valid file for another name is <see cref="SidecarStatus.IdentityMismatch"/>.
/// A file with a known section of the wrong shape, an entry out of range or a newer schema is <see cref="SidecarStatus.Unreadable"/>, not repaired.
/// </remarks>
public sealed class PlayerSidecar
{
    public const int SchemaVersion = 1;

    /// <summary>The number of eras (<c>EraGateTable.EraCount</c>): 0 to 4.</summary>
    public const int EraCount = 5;

    /// <summary>The side of a world map, in cells (<c>WorldMap.Side</c>).</summary>
    public const int WorldSide = 64;

    /// <summary>The side of one tower or dungeon level, in cells.</summary>
    public const int LevelSide = 16;

    /// <summary>The number of levels of a tower or dungeon (<c>DungeonMap.LevelCount</c>).</summary>
    public const int LevelCount = 16;

    /// <summary>The highest map number a tower or dungeon entry may carry (one byte).</summary>
    public const int MaximumMap = 255;

    /// <summary>Files larger than this are not read.</summary>
    public const int MaximumBytes = 16 * 1024 * 1024;

    private const string SchemaVersionName = "schemaVersion", IdentityName = "identity", NameName = "name", KnownPeriodsName = "knownPeriods",
        WorldCellsName = "worldCells", MapCellsName = "mapCells", MapName = "map", LevelName = "level", CellsName = "cells",
        ConversationsName = "conversations", PersonName = "person", TextName = "text", DoorCellsName = "doorCells", EastWallsName = "eastWalls";
    private const int WorldBytes = WorldSide * WorldSide / 8;
    private const int EastColumn = LevelSide - 1;
    private const int LevelBytes = LevelSide * LevelSide / 8;
    private const int MaximumText = 4096;

    /// <summary>The most conversations one sidecar holds; later ones are not added.</summary>
    public const int MaximumConversations = 1000;

    private readonly bool[] _known = new bool[EraCount];
    private readonly byte[][] _world = new byte[EraCount][];
    private readonly SortedDictionary<(int Map, int Level), byte[]> _levels = [];
    private readonly SortedDictionary<(int Map, int Level), byte[]> _doors = [];
    private readonly SortedDictionary<(int Map, int Level), byte[]> _east = [];
    private readonly List<Conversation> _conversations = [];
    private readonly HashSet<Conversation> _conversationSet = [];
    private readonly JsonObject _unknown;

    private PlayerSidecar(string name, JsonObject unknown)
    {
        Name = name;
        _unknown = unknown;
    }

    /// <summary>The character name this file belongs to (the identity).</summary>
    public string Name { get; }

    /// <summary>The conversations heard, oldest first; each person and text pair appears once.</summary>
    public IReadOnlyList<Conversation> Conversations => _conversations;

    /// <summary>An empty sidecar for the named character.</summary>
    public static PlayerSidecar Create(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new(name, []);
    }

    /// <summary>Whether the player knows the period of the given era (0 to 4).</summary>
    public bool IsPeriodKnown(int era) => InEra(era) && _known[era];

    /// <summary>Marks an era's period known. Returns whether anything changed; an era outside 0 to 4 changes nothing.</summary>
    public bool MarkPeriodKnown(int era)
    {
        if (!InEra(era) || _known[era])
        {
            return false;
        }

        _known[era] = true;
        return true;
    }

    /// <summary>Whether a world-map cell of an era has been seen. Coordinates outside 0 to 63 are never seen.</summary>
    public bool IsWorldCellSeen(int era, int x, int y) =>
        InEra(era) && InSide(x, WorldSide) && InSide(y, WorldSide) && _world[era] is { } bits && Get(bits, (y * WorldSide) + x);

    /// <summary>Marks a world-map cell seen. Returns whether anything changed.</summary>
    public bool MarkWorldCellSeen(int era, int x, int y)
    {
        if (!InEra(era) || !InSide(x, WorldSide) || !InSide(y, WorldSide))
        {
            return false;
        }

        return Set(_world[era] ??= new byte[WorldBytes], (y * WorldSide) + x);
    }

    /// <summary>Marks every cell of an era's world map seen (the helm's map, U2-H3). Returns whether anything changed.</summary>
    public bool MarkAllWorldCellsSeen(int era)
    {
        if (!InEra(era))
        {
            return false;
        }

        var bits = _world[era] ??= new byte[WorldBytes];
        bool changed = bits.Any(b => b != 0xff);
        Array.Fill(bits, (byte)0xff);
        return changed;
    }

    /// <summary>Whether a cell of a tower or dungeon level has been seen.</summary>
    public bool IsMapCellSeen(int map, int level, int x, int y) =>
        InMap(map, level) && InSide(x, LevelSide) && InSide(y, LevelSide)
        && _levels.TryGetValue((map, level), out var bits) && Get(bits, (y * LevelSide) + x);

    /// <summary>Marks a tower or dungeon cell seen. Returns whether anything changed.</summary>
    public bool MarkMapCellSeen(int map, int level, int x, int y) => MarkLevelCell(_levels, map, level, x, y);

    /// <summary>Whether a secret door of a tower or dungeon level is known: the Avatar or a monster has been seen in it, so the map shows it as a door.</summary>
    public bool IsDoorKnown(int map, int level, int x, int y) =>
        InMap(map, level) && InSide(x, LevelSide) && InSide(y, LevelSide)
        && _doors.TryGetValue((map, level), out var bits) && Get(bits, (y * LevelSide) + x);

    /// <summary>Whether the wall past the east edge of a row of a tower or dungeon level has been seen (the game reads it as the west wall of the next row, which is a different sighting).</summary>
    public bool IsEastWallSeen(int map, int level, int y) =>
        InMap(map, level) && InSide(y, LevelSide) && _east.TryGetValue((map, level), out var bits) && Get(bits, (y * LevelSide) + EastColumn);

    /// <summary>Marks the east wall of a row seen. Returns whether anything changed.</summary>
    public bool MarkEastWallSeen(int map, int level, int y) => MarkLevelCell(_east, map, level, EastColumn, y);

    /// <summary>Marks a secret door known. Returns whether anything changed.</summary>
    public bool MarkDoorKnown(int map, int level, int x, int y) => MarkLevelCell(_doors, map, level, x, y);

    /// <summary>
    /// Adds everything remembered for map <paramref name="from"/> (cells seen, secret doors known, east walls seen) to map <paramref name="to"/>, as a union; <paramref name="from"/> is left as it is
    /// (U2-H3, #304: eras with the same dungeon share one memory, and an older file kept one for each era). Returns whether <paramref name="to"/> changed.
    /// </summary>
    public bool MergeMap(int from, int to)
    {
        if (from == to || !InMap(from, 0) || !InMap(to, 0))
        {
            return false;
        }

        bool changed = MergeLevels(_levels, from, to);
        changed |= MergeLevels(_doors, from, to);
        return MergeLevels(_east, from, to) | changed;
    }

    private static bool MergeLevels(SortedDictionary<(int Map, int Level), byte[]> levels, int from, int to)
    {
        bool changed = false;
        for (int level = 0; level < LevelCount; level++)
        {
            if (!levels.TryGetValue((from, level), out var source))
            {
                continue;
            }

            if (!levels.TryGetValue((to, level), out var target))
            {
                target = new byte[LevelBytes];
                levels[(to, level)] = target;
            }

            for (int i = 0; i < target.Length; i++)
            {
                byte merged = (byte)(target[i] | source[i]);
                changed |= merged != target[i];
                target[i] = merged;
            }
        }

        return changed;
    }

    private static bool MarkLevelCell(SortedDictionary<(int Map, int Level), byte[]> levels, int map, int level, int x, int y)
    {
        if (!InMap(map, level) || !InSide(x, LevelSide) || !InSide(y, LevelSide))
        {
            return false;
        }

        if (!levels.TryGetValue((map, level), out var bits))
        {
            bits = new byte[LevelBytes];
            levels[(map, level)] = bits;
        }

        return Set(bits, (y * LevelSide) + x);
    }

    /// <summary>
    /// Records a conversation. A person and text pair already held is not added again. Returns whether it was added; an empty text, one over 4096 characters, or a 1001st
    /// entry is refused. Before it is compared and kept, the pair is cleaned so that writing the file cannot fail: a lone UTF-16 surrogate becomes U+FFFD and a control character
    /// other than the line feed becomes a space.
    /// </summary>
    public bool AddConversation(string person, string text)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length is 0 or > MaximumText || person.Length > MaximumText || _conversations.Count >= MaximumConversations)
        {
            return false;
        }

        Conversation entry = new(Clean(person), Clean(text));
        if (!_conversationSet.Add(entry))
        {
            return false;
        }

        _conversations.Add(entry);
        return true;
    }

    /// <summary>
    /// Reads a file. On <see cref="SidecarStatus.Usable"/> the sidecar is returned; on any other status it is null and the caller starts from <see cref="Create"/>.
    /// </summary>
    /// <param name="utf8">The file's bytes.</param>
    /// <param name="expectedName">The name of the character in <c>PLAYER</c>.</param>
    /// <param name="sidecar">The parsed sidecar when usable.</param>
    public static SidecarStatus Parse(ReadOnlySpan<byte> utf8, string expectedName, out PlayerSidecar? sidecar)
    {
        ArgumentNullException.ThrowIfNull(expectedName);
        sidecar = null;
        if (utf8.Length > MaximumBytes)
        {
            return SidecarStatus.Unreadable;
        }

        JsonObject? root;
        try
        {
            root = JsonNode.Parse(utf8) as JsonObject;
        }
        catch (JsonException)
        {
            return SidecarStatus.Unreadable;
        }

        if (root is null || root[SchemaVersionName] is not JsonValue versionValue || !versionValue.TryGetValue(out int version) || version is < 1 or > SchemaVersion
            || root[IdentityName] is not JsonObject identity || identity[NameName] is not JsonValue nameValue || !nameValue.TryGetValue(out string? name) || name is null)
        {
            return SidecarStatus.Unreadable;
        }

        if (name != expectedName)
        {
            return SidecarStatus.IdentityMismatch;
        }

        PlayerSidecar result = new(name, []);
        if (!result.ReadKnownSections(root))
        {
            return SidecarStatus.Unreadable;
        }

        foreach (var property in root.ToArray())
        {
            if (property.Key is not (SchemaVersionName or IdentityName or KnownPeriodsName or WorldCellsName or MapCellsName or DoorCellsName or EastWallsName or ConversationsName))
            {
                _ = root.Remove(property.Key);
                result._unknown[property.Key] = property.Value;
            }
        }

        sidecar = result;
        return SidecarStatus.Usable;
    }

    /// <summary>The file's content: UTF-8 JSON, indented. Empty sections are left out.</summary>
    public byte[] ToUtf8()
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber(SchemaVersionName, SchemaVersion);
            writer.WriteStartObject(IdentityName);
            writer.WriteString(NameName, Name);
            writer.WriteEndObject();
            WriteKnownPeriods(writer);
            WriteWorldCells(writer);
            WriteMapCells(writer, MapCellsName, _levels);
            WriteMapCells(writer, DoorCellsName, _doors);
            WriteMapCells(writer, EastWallsName, _east);
            WriteConversations(writer);
            foreach (var section in _unknown)
            {
                writer.WritePropertyName(section.Key);
                if (section.Value is null)
                {
                    writer.WriteNullValue();
                }
                else
                {
                    section.Value.WriteTo(writer);
                }
            }

            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static string Clean(string text)
    {
        var builder = new System.Text.StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                _ = builder.Append(c).Append(text[++i]);
            }
            else if (char.IsSurrogate(c))
            {
                _ = builder.Append('\uFFFD');
            }
            else
            {
                _ = builder.Append(char.IsControl(c) && c != '\n' ? ' ' : c);
            }
        }

        return builder.ToString();
    }

    private static bool InEra(int era) => era is >= 0 and < EraCount;

    private static bool InSide(int value, int side) => value >= 0 && value < side;

    private static bool InMap(int map, int level) => map is >= 0 and <= MaximumMap && level is >= 0 and < LevelCount;

    private static bool Get(byte[] bits, int index) => (bits[index >> 3] & (1 << (index & 7))) != 0;

    private static bool Set(byte[] bits, int index)
    {
        byte mask = (byte)(1 << (index & 7));
        if ((bits[index >> 3] & mask) != 0)
        {
            return false;
        }

        bits[index >> 3] |= mask;
        return true;
    }

    private static bool TryHex(JsonNode? node, int bytes, out byte[] value)
    {
        value = [];
        if (node is not JsonValue text || !text.TryGetValue(out string? hex) || hex is null || hex.Length != bytes * 2 || !IsHex(hex))
        {
            return false;
        }

        value = Convert.FromHexString(hex);
        return true;
    }

    private static bool IsHex(string text) => text.All(char.IsAsciiHexDigit);

    private bool ReadKnownSections(JsonObject root) =>
        ReadKnownPeriods(root[KnownPeriodsName]) && ReadWorldCells(root[WorldCellsName]) && ReadMapCells(root[MapCellsName], _levels) && ReadMapCells(root[DoorCellsName], _doors) && ReadMapCells(root[EastWallsName], _east)
        && ReadConversations(root[ConversationsName]);

    private bool ReadKnownPeriods(JsonNode? node)
    {
        if (node is null)
        {
            return true;
        }

        if (node is not JsonArray array || array.Count != EraCount)
        {
            return false;
        }

        for (int era = 0; era < EraCount; era++)
        {
            if (array[era] is not JsonValue value || !value.TryGetValue(out bool known))
            {
                return false;
            }

            _known[era] = known;
        }

        return true;
    }

    private bool ReadWorldCells(JsonNode? node)
    {
        if (node is null)
        {
            return true;
        }

        if (node is not JsonObject eras)
        {
            return false;
        }

        foreach (var entry in eras)
        {
            if (!int.TryParse(entry.Key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int era) || !InEra(era)
                || !TryHex(entry.Value, WorldBytes, out var bits))
            {
                return false;
            }

            _world[era] = bits;
        }

        return true;
    }

    private static bool ReadMapCells(JsonNode? node, SortedDictionary<(int Map, int Level), byte[]> levels)
    {
        if (node is null)
        {
            return true;
        }

        if (node is not JsonArray array)
        {
            return false;
        }

        foreach (var item in array)
        {
            if (item is not JsonObject entry || entry[MapName] is not JsonValue map || !map.TryGetValue(out int mapNumber)
                || entry[LevelName] is not JsonValue level || !level.TryGetValue(out int levelNumber) || !InMap(mapNumber, levelNumber)
                || !TryHex(entry[CellsName], LevelBytes, out var bits) || !levels.TryAdd((mapNumber, levelNumber), bits))
            {
                return false;
            }
        }

        return true;
    }

    private bool ReadConversations(JsonNode? node)
    {
        if (node is null)
        {
            return true;
        }

        if (node is not JsonArray array)
        {
            return false;
        }

        foreach (var item in array)
        {
            if (item is not JsonObject entry || entry[PersonName] is not JsonValue person || !person.TryGetValue(out string? who) || who is null
                || entry[TextName] is not JsonValue text || !text.TryGetValue(out string? said) || said is null)
            {
                return false;
            }

            _ = AddConversation(who, said);
        }

        return true;
    }

    private void WriteKnownPeriods(Utf8JsonWriter writer)
    {
        if (!_known.Any(known => known))
        {
            return;
        }

        writer.WriteStartArray(KnownPeriodsName);
        foreach (bool known in _known)
        {
            writer.WriteBooleanValue(known);
        }

        writer.WriteEndArray();
    }

    private void WriteWorldCells(Utf8JsonWriter writer)
    {
        if (_world.All(bits => bits is null || !bits.Any(b => b != 0)))
        {
            return;
        }

        writer.WriteStartObject(WorldCellsName);
        for (int era = 0; era < EraCount; era++)
        {
            if (_world[era] is { } bits && bits.Any(b => b != 0))
            {
                writer.WriteString(era.ToString(System.Globalization.CultureInfo.InvariantCulture), Convert.ToHexStringLower(bits));
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteMapCells(Utf8JsonWriter writer, string section, SortedDictionary<(int Map, int Level), byte[]> levels)
    {
        var used = levels.Where(level => level.Value.Any(b => b != 0)).ToArray();
        if (used.Length == 0)
        {
            return;
        }

        writer.WriteStartArray(section);
        foreach (var level in used)
        {
            writer.WriteStartObject();
            writer.WriteNumber(MapName, level.Key.Map);
            writer.WriteNumber(LevelName, level.Key.Level);
            writer.WriteString(CellsName, Convert.ToHexStringLower(level.Value));
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private void WriteConversations(Utf8JsonWriter writer)
    {
        if (_conversations.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(ConversationsName);
        foreach (var entry in _conversations)
        {
            writer.WriteStartObject();
            writer.WriteString(PersonName, entry.Person);
            writer.WriteString(TextName, entry.Text);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}

/// <summary>One conversation heard: the person (guard, cleric, jester and so on) and what they said. The pair is the identity (decision U2-P5).</summary>
/// <param name="Person">Who spoke.</param>
/// <param name="Text">What they said.</param>
public readonly record struct Conversation(string Person, string Text);
