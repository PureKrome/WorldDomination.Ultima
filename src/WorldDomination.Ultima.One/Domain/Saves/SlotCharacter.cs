using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// A read-only decoding of one 820-byte player record (docs/ultima1/formats.md) for the save slot details panel. Nothing here writes, and no
/// field is validated beyond the roster rules: words are read as the game reads them (signed 16-bit), and a race or class outside
/// the game's tables has no name. Level is <c>experience / 1000 + 1</c> as a signed word, OUT <c>player_level</c> (<c>1000:b941</c>).
/// </summary>
public sealed class SlotCharacter
{
    /// <summary>The number of castle quests (1 to 8).</summary>
    public const int QuestCount = 8;

    // docs/ultima1/formats.md offsets; the quest words are at 0x3a + 2 * castle for castles 1 to 8.
    private const int RaceOffset = 0x10, ClassOffset = 0x12, SexOffset = 0x14, HitPointsOffset = 0x16, CoinsOffset = 0x24;
    private const int ExperienceOffset = 0x26, FoodOffset = 0x28, QuestBase = 0x3a, ExperiencePerLevel = 1000;
    private const int StatCount = 6, FirstStatOffset = 0x18;

    private SlotCharacter(string name)
    {
        Name = name;
    }

    /// <summary>Gets the character name as the roster reads it.</summary>
    public string Name { get; }

    /// <summary>Gets the race name (DS:2824), or null when the race word is not 0 to 3.</summary>
    public string? Race { get; private init; }

    /// <summary>Gets the class name (DS:2844), or null when the class word is not 0 to 3.</summary>
    public string? Class { get; private init; }

    /// <summary>Gets a value indicating whether the sex word is non-zero.</summary>
    public bool IsFemale { get; private init; }

    /// <summary>Gets the hit points (signed word).</summary>
    public int HitPoints { get; private init; }

    /// <summary>Gets the food (signed word).</summary>
    public int Food { get; private init; }

    /// <summary>Gets the experience (signed word).</summary>
    public int Experience { get; private init; }

    /// <summary>Gets the level, <c>experience / 1000 + 1</c> with signed division (OUT <c>1000:b941</c>).</summary>
    public int Level { get; private init; }

    /// <summary>Gets the coins, counted in copper pence (signed word).</summary>
    public int Coins { get; private init; }

    /// <summary>Gets strength, agility, stamina, charisma, wisdom, intelligence in record order.</summary>
    public IReadOnlyList<int> Stats { get; private init; } = [];

    /// <summary>Gets the weapons owned other than bare hands.</summary>
    public IReadOnlyList<SlotItem> Weapons { get; private init; } = [];

    /// <summary>Gets the armour owned other than skin.</summary>
    public IReadOnlyList<SlotItem> Armour { get; private init; } = [];

    /// <summary>Gets the spells owned other than Prayer.</summary>
    public IReadOnlyList<SlotItem> Spells { get; private init; } = [];

    /// <summary>Gets the gems held (red, green, blue, white), with a count.</summary>
    public IReadOnlyList<SlotItem> Gems { get; private init; } = [];

    /// <summary>Gets the eight castle quest words (castle 1 first): -1 in progress, 1 done and not yet reported, 0 none.</summary>
    public IReadOnlyList<int> Quests { get; private init; } = [];

    /// <summary>Gets a value indicating whether hit points and food are both above zero (the game's death test).</summary>
    public bool IsAlive => HitPoints > 0 && Food > 0;

    /// <summary>Gets the coins as gold crowns, silver pieces and copper pence (OUT <c>cmd_ztats</c>).</summary>
    public (int Gold, int Silver, int Copper) CoinParts => (Coins / 100, Coins % 100 / 10, Coins % 10);

    /// <summary>Gets the quests the record marks done (1).</summary>
    public int QuestsDone => Quests.Count(state => state == 1);

    /// <summary>Gets the quests the record marks in progress (-1).</summary>
    public int QuestsInProgress => Quests.Count(state => state == -1);

    /// <summary>Decodes a record that passes the roster rules.</summary>
    /// <param name="record">Exactly 820 bytes.</param>
    /// <returns>The character, or null when the record fails the roster rules (<see cref="SaveSlot.Read"/>).</returns>
    public static SlotCharacter? Decode(ReadOnlySpan<byte> record)
    {
        if (SaveSlot.Read(record).Name is not { } name)
        {
            return null;
        }

        int race = Word(record, RaceOffset), role = Word(record, ClassOffset);
        int experience = Word(record, ExperienceOffset);
        return new SlotCharacter(name)
        {
            Race = (uint)race < OutData.RaceNames.Count ? OutData.RaceNames[race] : null,
            Class = (uint)role < OutData.ClassNames.Count ? OutData.ClassNames[role] : null,
            IsFemale = Word(record, SexOffset) != 0,
            HitPoints = Word(record, HitPointsOffset),
            Food = Word(record, FoodOffset),
            Experience = experience,
            Level = experience / ExperiencePerLevel + 1,
            Coins = Word(record, CoinsOffset),
            Stats = Words(record, FirstStatOffset, StatCount),
            Weapons = Owned(record, OutItemKind.Weapon, 0x60, 1),
            Armour = Owned(record, OutItemKind.Armour, 0x54, 1),
            Spells = Owned(record, OutItemKind.Spell, 0x80, 1),
            Gems = Owned(record, OutItemKind.Gem, 0x4c, 0),
            Quests = Words(record, QuestBase + 2, QuestCount)
        };
    }

    private static List<SlotItem> Owned(ReadOnlySpan<byte> record, OutItemKind kind, int start, int first)
    {
        var items = new List<SlotItem>();
        for (int index = first; index < OutInventory.Count(kind); index++)
        {
            int count = Word(record, start + 2 * index);
            if (count != 0)
            {
                items.Add(new(OutItemNames.Get(kind, index), count));
            }
        }

        return items;
    }

    private static int[] Words(ReadOnlySpan<byte> record, int offset, int count)
    {
        var words = new int[count];
        for (int i = 0; i < count; i++)
        {
            words[i] = Word(record, offset + 2 * i);
        }

        return words;
    }

    private static int Word(ReadOnlySpan<byte> record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record[offset..]);
}
