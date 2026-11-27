using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The <c>dungeonMaps</c> section of the slot sidecar (U1-15): one <see cref="DungeonMap"/> per entrance and level, oldest visit
/// first, so the last one is the level seen most recently. Entries this build cannot read are kept as they were.
/// </summary>
internal sealed class DungeonMapBook
{
    internal const string SectionName = "dungeonMaps";
    private const string XName = "x", YName = "y", LevelName = "level", RowsName = "rows";
    private const char UnseenChar = '?', OpenChar = '.', WallChar = '#', DoorChar = 'D', UpChar = '^', DownChar = 'v';
    private const char SecretChar = 's', FoundSecretChar = 'S', FieldChar = 'f';
    private readonly List<DungeonMap> _maps = [];
    private readonly List<JsonNode?> _foreign = [];

    internal IReadOnlyList<DungeonMap> Maps => _maps;

    internal bool IsEmpty => _maps.Count == 0 && _foreign.Count == 0;

    internal static DungeonMapBook Read(JsonArray array)
    {
        DungeonMapBook book = new();
        foreach (var node in array)
        {
            if (TryReadMap(node, out var map) && book.Find(map.EntranceX, map.EntranceY, map.Level) is null)
            {
                book._maps.Add(map);
            }
            else
            {
                book._foreign.Add(node?.DeepClone());
            }
        }

        return book;
    }

    /// <summary>Hides every found secret door again, on every level (a level was left or generated again, #183). Returns whether anything changed.</summary>
    internal bool HideFoundSecretDoors()
    {
        bool changed = false;
        foreach (var map in _maps)
        {
            changed |= map.HideFoundSecretDoors();
        }

        return changed;
    }

    /// <summary>
    /// The level was generated again (#187): every seen cell of it takes what the new grid holds, so the map shows the force fields the level has
    /// back, drops the ones created before, and hides found secret doors again unless the new grid keeps them. Returns whether anything changed.
    /// </summary>
    internal bool ResetLevel(int entranceX, int entranceY, int level, Func<int, int, DungeonMapFeature> now) =>
        Find(entranceX, entranceY, level)?.ResetSeen(now) ?? false;

    /// <summary>Marks the cells seen in one view and moves that level to the end of the list. Returns whether anything changed.</summary>
    internal bool Record(int entranceX, int entranceY, int level, IEnumerable<(int X, int Y, DungeonMapFeature Feature)> cells)
    {
        var map = Find(entranceX, entranceY, level);
        bool created = map is null;
        map ??= new DungeonMap(entranceX, entranceY, level);
        bool changed = created;
        foreach (var (x, y, feature) in cells)
        {
            changed |= map.Mark(x, y, feature);
        }

        if (created)
        {
            _maps.Add(map);
        }
        else if (!ReferenceEquals(_maps[^1], map))
        {
            _ = _maps.Remove(map);
            _maps.Add(map);
            changed = true;
        }

        return changed;
    }

    internal JsonArray ToJson()
    {
        JsonArray array = [];
        foreach (var map in _maps)
        {
            JsonArray rows = [];
            for (int y = 0; y < DungeonMap.Size; y++)
            {
                rows.Add((JsonNode?)JsonValue.Create(new string([.. Enumerable.Range(0, DungeonMap.Size).Select(x => ToChar(map.At(x, y)))])));
            }

            array.Add((JsonNode?)new JsonObject
            {
                [XName] = JsonValue.Create(map.EntranceX),
                [YName] = JsonValue.Create(map.EntranceY),
                [LevelName] = JsonValue.Create(map.Level),
                [RowsName] = rows
            });
        }

        foreach (var node in _foreign)
        {
            array.Add(node?.DeepClone());
        }

        return array;
    }

    private DungeonMap? Find(int entranceX, int entranceY, int level) =>
        _maps.Find(map => map.Matches(entranceX, entranceY, level));

    private static bool TryReadMap(JsonNode? node, out DungeonMap map)
    {
        map = null!; // Only read when this returns true.
        if (node is not JsonObject item
            || item[XName] is not JsonValue x || !x.TryGetValue(out int entranceX)
            || item[YName] is not JsonValue y || !y.TryGetValue(out int entranceY)
            || item[LevelName] is not JsonValue level || !level.TryGetValue(out int levelNumber)
            || levelNumber is < DungeonMap.FirstLevel or > DungeonMap.LastLevel
            || item[RowsName] is not JsonArray rows || rows.Count != DungeonMap.Size)
        {
            return false;
        }

        DungeonMap result = new(entranceX, entranceY, levelNumber);
        for (int row = 0; row < DungeonMap.Size; row++)
        {
            if (rows[row] is not JsonValue value || !value.TryGetValue(out string? text) || text is null || text.Length != DungeonMap.Size)
            {
                return false;
            }

            for (int column = 0; column < DungeonMap.Size; column++)
            {
                if (FromChar(text[column]) is not { } feature)
                {
                    return false;
                }

                result.Set(column, row, feature);
            }
        }

        map = result;
        return true;
    }

    private static char ToChar(DungeonMapFeature feature) => feature switch
    {
        DungeonMapFeature.Open => OpenChar,
        DungeonMapFeature.Wall => WallChar,
        DungeonMapFeature.Door => DoorChar,
        DungeonMapFeature.LadderUp => UpChar,
        DungeonMapFeature.LadderDown => DownChar,
        DungeonMapFeature.SecretDoor => SecretChar,
        DungeonMapFeature.FoundSecretDoor => FoundSecretChar,
        DungeonMapFeature.ForceField => FieldChar,
        _ => UnseenChar
    };

    private static DungeonMapFeature? FromChar(char character) => character switch
    {
        UnseenChar => DungeonMapFeature.Unseen,
        OpenChar => DungeonMapFeature.Open,
        WallChar => DungeonMapFeature.Wall,
        DoorChar => DungeonMapFeature.Door,
        UpChar => DungeonMapFeature.LadderUp,
        DownChar => DungeonMapFeature.LadderDown,
        SecretChar => DungeonMapFeature.SecretDoor,
        FoundSecretChar => DungeonMapFeature.FoundSecretDoor,
        FieldChar => DungeonMapFeature.ForceField,
        _ => null
    };
}
