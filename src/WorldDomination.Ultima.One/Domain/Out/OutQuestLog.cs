using System.Globalization;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>One quest in the quest log: the king's castle, whether it is done, and the lines that describe it.</summary>
/// <param name="Heading">The castle name (DS:307c), the king who gave the quest.</param>
/// <param name="Done">True once the quest is completed (awaiting the reward, or rewarded); false while it is in progress.</param>
/// <param name="Lines">The quest and outcome in the game's own words, top to bottom.</param>
public sealed record OutQuestEntry(string Heading, bool Done, IReadOnlyList<string> Lines);

/// <summary>
/// The quest log (enhancements 8): the quests the record holds (word at <c>0x3a + 2 * castle</c>: -1 in progress, 1 done and not yet
/// reported) followed by the rewards already given, from the slot sidecar. Every word is a ported OUT string: the castle name
/// (DS:307c), the quest the king gives (DS:1328 or DS:12df with the landmark or monster name), "completed thy quest." (DS:1555) and the
/// reward as the king says it (DS:1361 to DS:1382, or the gem screens at 7738). The log adds no wording of its own.
/// </summary>
public static class OutQuestLog
{
    private const int FirstCastleLocation = 32, FirstLandmarkLocation = 41, LastCastle = 8;
    private const int Pending = -1, Complete = 1;

    /// <summary>Builds the log.</summary>
    /// <param name="quests">The record's eight castle quest words, castle 1 first.</param>
    /// <param name="history">The rewards given, oldest first.</param>
    /// <returns>The in-progress and awaiting-reward quests by castle, then the rewarded ones oldest first.</returns>
    public static IReadOnlyList<OutQuestEntry> Build(IReadOnlyList<int> quests, IReadOnlyList<QuestHistoryEntry> history)
    {
        ArgumentNullException.ThrowIfNull(quests);
        ArgumentNullException.ThrowIfNull(history);
        List<OutQuestEntry> entries = [];
        for (int castle = 1; castle <= Math.Min(quests.Count, LastCastle); castle++)
        {
            if (quests[castle - 1] == Pending)
            {
                entries.Add(new(Heading(castle), Done: false, [QuestText(castle)]));
            }
            else if (quests[castle - 1] == Complete)
            {
                entries.Add(new(Heading(castle), Done: true, [QuestText(castle), OutText.QuestDoneSecond]));
            }
        }

        foreach (var entry in history)
        {
            if (entry.Castle is >= 1 and <= LastCastle && RewardText(entry) is { } reward)
            {
                entries.Add(new(Heading(entry.Castle), Done: true, [QuestText(entry.Castle), OutText.QuestDoneSecond, reward]));
            }
        }

        return entries;
    }

    private static string Heading(int castle) => OutData.LocationNames[FirstCastleLocation + castle];

    // 7526: an odd castle sends the player to a landmark (DS:1328), an even one to kill a monster (DS:12df).
    private static string QuestText(int castle) => (castle & 1) != 0
        ? OutText.FindFirst + " " + OutData.LocationNames[FirstLandmarkLocation + LastCastle - castle]
        : OutText.KillFirst + " " + OutSession.QuestMonsters[castle / 2 - 1].Trim();

    private static string? RewardText(QuestHistoryEntry entry)
    {
        if (entry.Reward == QuestReward.Strength)
        {
            // 769d: the amount, DS:137b, an "s" unless it is one, and DS:1382.
            return OutText.ForThisGive + " " + entry.Value.ToString(CultureInfo.InvariantCulture) + OutText.PointWord
                + (entry.Value != 1 ? "s" : string.Empty) + OutText.OfStrength;
        }

        // 7738: the last lines of the gem screen for that continent, which name the gem.
        if ((uint)entry.Value >= (uint)OutSession.GemScreens.Length)
        {
            return null;
        }

        var screen = OutSession.GemScreens[entry.Value];
        return string.Join(' ', screen.Where(line => line.Row >= 0xc).Select(line => line.Text.Trim()));
    }
}
