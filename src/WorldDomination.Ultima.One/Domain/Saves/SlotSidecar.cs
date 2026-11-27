using System.Text.Json;
using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>Why a sidecar file was or was not used.</summary>
internal enum SidecarStatus
{
    Usable,

    /// <summary>The file belongs to another character; ignore it when reading (the next save overwrites it).</summary>
    IdentityMismatch,

    /// <summary>Not JSON in the expected shape, or a schema this build does not understand; ignore it when reading (the next save overwrites it).</summary>
    Unreadable
}

/// <summary>The per-slot companion file <c>PLAYERn.U1.json</c> (U1-15): data the 820-byte record has no room for.</summary>
/// <remarks>In a usable file, sections other than the ones this build knows are kept verbatim on rewrite.</remarks>
public sealed class SlotSidecar
{
    public const int SchemaVersion = 1;
    internal const string FileSuffix = ".json";
    internal const int MaximumBytes = 16 * 1024 * 1024;
    private const string SchemaVersionName = "schemaVersion", IdentityName = "identity", NameName = "name",
        SeedName = "seed", QuestHistoryName = "questHistory", CastleName = "castle", RewardName = "reward",
        ValueName = "value", TurnsName = "turns", StrengthName = "strength", GemName = "gem";
    private readonly JsonObject _sections;
    private readonly DungeonMapBook _maps;

    private SlotSidecar(SlotIdentity identity, JsonObject sections, DungeonMapBook maps)
    {
        Identity = identity;
        _sections = sections;
        _maps = maps;
    }

    public SlotIdentity Identity { get; }

    /// <summary>The quest rewards recorded so far, oldest first. Malformed entries from other tools are skipped.</summary>
    public IReadOnlyList<QuestHistoryEntry> QuestHistory
    {
        get
        {
            List<QuestHistoryEntry> entries = [];
            if (_sections[QuestHistoryName] is JsonArray array)
            {
                foreach (var node in array)
                {
                    if (TryReadEntry(node, out var entry))
                    {
                        entries.Add(entry);
                    }
                }
            }

            return entries;
        }
    }

    /// <summary>The dungeon levels seen so far, oldest visit first (the last is the most recent). Recorded whatever the dungeon map setting (U1-15).</summary>
    public IReadOnlyList<DungeonMap> DungeonMaps => _maps.Maps;

    /// <summary>A sidecar with no sections, for a character whose slot has none.</summary>
    public static SlotSidecar Create(SlotIdentity identity) => new(identity, [], new());

    public void AddQuestHistory(QuestHistoryEntry entry)
    {
        if (_sections[QuestHistoryName] is not JsonArray array)
        {
            array = [];
            _sections[QuestHistoryName] = array;
        }

        array.Add((JsonNode?)new JsonObject
        {
            [CastleName] = JsonValue.Create(entry.Castle),
            [RewardName] = JsonValue.Create(entry.Reward == QuestReward.Gem ? GemName : StrengthName),
            [ValueName] = JsonValue.Create(entry.Value),
            [TurnsName] = JsonValue.Create(entry.Turns)
        });
    }

    /// <summary>Marks the given cells seen on one dungeon level and makes it the most recent. Returns whether anything changed.</summary>
    internal bool RecordDungeonCells(int entranceX, int entranceY, int level, IEnumerable<(int X, int Y, DungeonMapFeature Feature)> cells) =>
        _maps.Record(entranceX, entranceY, level, cells);

    /// <summary>Resets the seen cells of one level to what its new grid holds (the level was generated again, #187). Returns whether anything changed.</summary>
    internal bool ResetDungeonLevel(int entranceX, int entranceY, int level, Func<int, int, DungeonMapFeature> now) =>
        _maps.ResetLevel(entranceX, entranceY, level, now);

    /// <summary>Hides every found secret door again (a level was left or generated again, #183). Returns whether anything changed.</summary>
    internal bool HideFoundSecretDoors() => _maps.HideFoundSecretDoors();

    internal static SidecarStatus Parse(ReadOnlySpan<byte> utf8, SlotIdentity expected, out SlotSidecar? sidecar)
    {
        sidecar = null;
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(utf8) as JsonObject;
        }
        catch (JsonException)
        {
            return SidecarStatus.Unreadable;
        }

        if (root is null || !TryReadIdentity(root, out int version, out var identity) || version is < 1 or > SchemaVersion
            || (root[QuestHistoryName] is { } history && history is not JsonArray)
            || (root[DungeonMapBook.SectionName] is { } maps && maps is not JsonArray))
        {
            return SidecarStatus.Unreadable;
        }

        if (identity != expected)
        {
            return SidecarStatus.IdentityMismatch;
        }

        JsonObject sections = [];
        DungeonMapBook book = root[DungeonMapBook.SectionName] is JsonArray mapArray ? DungeonMapBook.Read(mapArray) : new();
        foreach (var property in root.ToArray())
        {
            if (property.Key is not (SchemaVersionName or IdentityName or DungeonMapBook.SectionName))
            {
                _ = root.Remove(property.Key);
                sections[property.Key] = property.Value;
            }
        }

        sidecar = new(identity, sections, book);
        return SidecarStatus.Usable;
    }

    internal byte[] ToUtf8()
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber(SchemaVersionName, SchemaVersion);
            writer.WriteStartObject(IdentityName);
            writer.WriteString(NameName, Identity.Name);
            writer.WriteNumber(SeedName, Identity.Seed);
            writer.WriteEndObject();
            foreach (var section in _sections)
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

            if (!_maps.IsEmpty)
            {
                writer.WritePropertyName(DungeonMapBook.SectionName);
                _maps.ToJson().WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static bool TryReadIdentity(JsonObject root, out int version, out SlotIdentity identity)
    {
        version = 0;
        identity = default;
        if (root[SchemaVersionName] is not JsonValue versionValue || !versionValue.TryGetValue(out version)
            || root[IdentityName] is not JsonObject node
            || node[NameName] is not JsonValue nameValue || !nameValue.TryGetValue(out string? name) || name is null
            || node[SeedName] is not JsonValue seedValue || !seedValue.TryGetValue(out int seed)
            || seed is < 0 or > ushort.MaxValue)
        {
            return false;
        }

        identity = new(name, (ushort)seed);
        return true;
    }

    private static bool TryReadEntry(JsonNode? node, out QuestHistoryEntry entry)
    {
        entry = default;
        if (node is not JsonObject item
            || item[CastleName] is not JsonValue castle || !castle.TryGetValue(out int castleNumber)
            || item[RewardName] is not JsonValue reward || !reward.TryGetValue(out string? kind)
            || item[ValueName] is not JsonValue value || !value.TryGetValue(out int amount)
            || item[TurnsName] is not JsonValue turns || !turns.TryGetValue(out uint turnCount))
        {
            return false;
        }

        QuestReward? parsed = kind switch { StrengthName => QuestReward.Strength, GemName => QuestReward.Gem, _ => null };
        if (parsed is null)
        {
            return false;
        }

        entry = new(castleNumber, parsed.Value, amount, turnCount);
        return true;
    }
}
