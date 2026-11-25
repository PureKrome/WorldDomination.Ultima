namespace WorldDomination.Ultima.One.Domain.Saves;

public enum QuestReward
{
    /// <summary>An odd castle's strength gain; <see cref="QuestHistoryEntry.Value"/> is the points gained.</summary>
    Strength,

    /// <summary>An even castle's gem; <see cref="QuestHistoryEntry.Value"/> is the gem index (0 red, 1 green, 2 blue, 3 white).</summary>
    Gem
}

/// <summary>One quest reward given by a king (U1-15). The record forgets the quest once this happens.</summary>
/// <param name="Castle">The castle number, 1 to 8 (the record's quest slot).</param>
/// <param name="Reward">The kind of reward.</param>
/// <param name="Value">Strength points gained, or the gem index.</param>
/// <param name="Turns">The game turn counter when the reward was given.</param>
public readonly record struct QuestHistoryEntry(int Castle, QuestReward Reward, int Value, uint Turns);
