using System.Text.Json;
using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>Why a sidecar file was or was not used.</summary>
internal enum SidecarStatus
{
    Usable,

    /// <summary>The file belongs to another character; leave it alone.</summary>
    IdentityMismatch,

    /// <summary>Not JSON in the expected shape, or a newer schema than this build understands; leave it alone.</summary>
    Unreadable
}

/// <summary>The per-slot companion file <c>PLAYERn.U1.json</c> (U1-15): data the 820-byte record has no room for.</summary>
/// <remarks>Sections other than the ones this build knows are kept verbatim so newer files survive older builds.</remarks>
public sealed class SlotSidecar
{
    public const int SchemaVersion = 1;
    internal const string FileSuffix = ".json";
    internal const int MaximumBytes = 16 * 1024 * 1024;
    private const string SchemaVersionName = "schemaVersion", IdentityName = "identity", NameName = "name",
        SeedName = "seed", QuestHistoryName = "questHistory", CastleName = "castle", RewardName = "reward",
        ValueName = "value", TurnsName = "turns", StrengthName = "strength", GemName = "gem";
    private readonly JsonObject _sections;

    private SlotSidecar(SlotIdentity identity, JsonObject sections)
    {
        Identity = identity;
        _sections = sections;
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

    /// <summary>A sidecar with no sections, for a character whose slot has none.</summary>
    public static SlotSidecar Create(SlotIdentity identity) => new(identity, []);

    public void AddQuestHistory(QuestHistoryEntry entry)
    {
        if (_sections[QuestHistoryName] is not JsonArray array)
        {
            array = [];
            _sections[QuestHistoryName] = array;
        }

        array.Add(new JsonObject
        {
            [CastleName] = JsonValue.Create(entry.Castle),
            [RewardName] = JsonValue.Create(entry.Reward == QuestReward.Gem ? GemName : StrengthName),
            [ValueName] = JsonValue.Create(entry.Value),
            [TurnsName] = JsonValue.Create(entry.Turns)
        });
    }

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
            || (root[QuestHistoryName] is { } history && history is not JsonArray))
        {
            return SidecarStatus.Unreadable;
        }

        if (identity != expected)
        {
            return SidecarStatus.IdentityMismatch;
        }

        JsonObject sections = [];
        foreach (var property in root.ToArray())
        {
            if (property.Key is not (SchemaVersionName or IdentityName))
            {
                _ = root.Remove(property.Key);
                sections[property.Key] = property.Value;
            }
        }

        sidecar = new(identity, sections);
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
