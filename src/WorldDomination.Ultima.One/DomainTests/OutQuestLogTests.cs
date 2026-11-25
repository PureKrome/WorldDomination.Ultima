using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The quest log (#164, enhancements 8): one test per quest state, each line a ported game string and nothing else.</summary>
public sealed class OutQuestLogTests
{
    private static readonly int[] None = [0, 0, 0, 0, 0, 0, 0, 0];

    private static int[] With(int castle, int state)
    {
        int[] quests = [.. None];
        quests[castle - 1] = state;
        return quests;
    }

    [Fact]
    public void Build_NoQuestsAndNoHistory_IsEmpty()
    {
        // Act.
        var log = OutQuestLog.Build(None, []);

        // Assert.
        log.ShouldBeEmpty();
    }

    [Fact]
    public void Build_OddCastleInProgress_AsksToFindTheLandmark()
    {
        // Act.
        var log = OutQuestLog.Build(With(1, -1), []);

        // Assert. DS:1328 and the landmark name from DS:307c.
        var entry = log.ShouldHaveSingleItem();
        entry.Heading.ShouldBe("The Castle of Lord British");
        entry.Done.ShouldBeFalse();
        entry.Lines.ShouldBe(["Go forth and find The Grave of the Lost Soul"]);
    }

    [Theory]
    [InlineData(2, "The Castle of the Lost King", "Go now and kill a Gelatinous Cube")]
    [InlineData(4, "The Castle Rondorin", "Go now and kill a Carrion Creeper")]
    [InlineData(6, "The Black Dragon's Castle", "Go now and kill a Lich")]
    [InlineData(8, "The Castle of Shamino", "Go now and kill a Balron")]
    public void Build_EvenCastleInProgress_AsksToKillTheMonster(int castle, string heading, string quest)
    {
        // Act.
        var log = OutQuestLog.Build(With(castle, -1), []);

        // Assert. DS:12df and the monster at DS:12f1, 1302, 1313 or 131d.
        var entry = log.ShouldHaveSingleItem();
        entry.Heading.ShouldBe(heading);
        entry.Done.ShouldBeFalse();
        entry.Lines.ShouldBe([quest]);
    }

    [Fact]
    public void Build_DoneAwaitingTheReward_SaysTheQuestIsCompleted()
    {
        // Act.
        var log = OutQuestLog.Build(With(3, 1), []);

        // Assert. DS:1555.
        var entry = log.ShouldHaveSingleItem();
        entry.Heading.ShouldBe("The Castle Barataria");
        entry.Done.ShouldBeTrue();
        entry.Lines.ShouldBe(["Go forth and find The Southern Sign Post", "completed thy quest."]);
    }

    [Theory]
    [InlineData(1, "For this I will give thee 1 point of strength.")]
    [InlineData(12, "For this I will give thee 12 points of strength.")]
    public void Build_StrengthRewardGiven_NamesTheStrengthGained(int amount, string reward)
    {
        // Arrange.
        var history = new[] { new QuestHistoryEntry(5, QuestReward.Strength, amount, 100) };

        // Act.
        var log = OutQuestLog.Build(None, history);

        // Assert. DS:1361, the amount, DS:137b, an "s" unless one, and DS:1382.
        var entry = log.ShouldHaveSingleItem();
        entry.Heading.ShouldBe("The Castle of Olympus");
        entry.Done.ShouldBeTrue();
        entry.Lines.ShouldBe(["Go forth and find The Pillar of Ozymandias", "completed thy quest.", reward]);
    }

    [Theory]
    [InlineData(0, "The king gives thee a red gem.")]
    [InlineData(1, "The king gives thee a green gem!")]
    [InlineData(2, "The king gives thee a blue gem!")]
    [InlineData(3, "The king also gives thee a white gem!")]
    public void Build_GemRewardGiven_NamesTheGem(int gem, string reward)
    {
        // Arrange.
        var history = new[] { new QuestHistoryEntry(2, QuestReward.Gem, gem, 100) };

        // Act.
        var log = OutQuestLog.Build(None, history);

        // Assert. The last lines of the 7738 gem screen for that continent.
        var entry = log.ShouldHaveSingleItem();
        entry.Done.ShouldBeTrue();
        entry.Lines.ShouldBe(["Go now and kill a Gelatinous Cube", "completed thy quest.", reward]);
    }

    [Fact]
    public void Build_InProgressThenHistory_ListsTheRecordFirstByCastleAndTheRewardsOldestFirst()
    {
        // Arrange.
        int[] quests = [.. None];
        quests[5] = -1;
        quests[0] = 1;
        var history = new[]
        {
            new QuestHistoryEntry(4, QuestReward.Gem, 1, 10),
            new QuestHistoryEntry(3, QuestReward.Strength, 2, 20)
        };

        // Act.
        var log = OutQuestLog.Build(quests, history);

        // Assert.
        log.Select(entry => (entry.Heading, entry.Done)).ShouldBe(
        [
            ("The Castle of Lord British", true),
            ("The Black Dragon's Castle", false),
            ("The Castle Rondorin", true),
            ("The Castle Barataria", true)
        ]);
    }

    [Fact]
    public void Build_HistoryOfAnUnknownCastleOrGem_IsSkippedNotInvented()
    {
        // Arrange.
        var history = new[]
        {
            new QuestHistoryEntry(0, QuestReward.Strength, 1, 1),
            new QuestHistoryEntry(9, QuestReward.Strength, 1, 1),
            new QuestHistoryEntry(2, QuestReward.Gem, 4, 1),
            new QuestHistoryEntry(2, QuestReward.Gem, -1, 1)
        };

        // Act.
        var log = OutQuestLog.Build(None, history);

        // Assert.
        log.ShouldBeEmpty();
    }

    [Fact]
    public void Build_AnyQuestState_UsesOnlyPortedGameStrings()
    {
        // Arrange.
        int[] quests = [-1, -1, 1, -1, 1, -1, -1, 1];
        var history = Enumerable.Range(1, 8).Select(castle => new QuestHistoryEntry(castle, castle % 2 == 1 ? QuestReward.Strength : QuestReward.Gem, castle % 4, 1)).ToArray();

        // Act.
        var lines = OutQuestLog.Build(quests, history).SelectMany(entry => entry.Lines.Prepend(entry.Heading)).ToList();

        // Assert. Every line starts with a game string: a castle, a quest, DS:1555 or a reward.
        string[] known =
        [
            "The Castle", "The Black Dragon's Castle", "The White Dragon's Castle", "Go forth and find ", "Go now and kill a ", "completed thy quest.",
            "For this I will give thee ", "The king gives thee a ", "The king also gives thee a "
        ];
        lines.ShouldAllBe(line => known.Any(start => line.StartsWith(start, StringComparison.Ordinal)));
    }

    [Fact]
    public void Session_QuestWordsInTheRecord_AreExposedInCastleOrder()
    {
        // Arrange.
        byte[] player = DungeonDataFixture.Player();
        BinaryPrimitives.WriteInt16LittleEndian(player.AsSpan(0x3a + 2 * 2), -1);
        BinaryPrimitives.WriteInt16LittleEndian(player.AsSpan(0x3a + 2 * 7), 1);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? player : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);

        // Act.
        var quests = session.Quests;
        var log = session.QuestLog;

        // Assert.
        quests.ShouldBe([0, -1, 0, 0, 0, 0, 1, 0]);
        log.Select(entry => entry.Done).ShouldBe([false, true]);
        log[0].Lines.ShouldBe(["Go now and kill a Gelatinous Cube"]);
        log[1].Lines.ShouldBe(["Go forth and find The Tower of Knowledge", "completed thy quest."]);
    }

    [Fact]
    public void DungeonText_NameAndLevel_AreTheGameStrings()
    {
        // Act.
        string name = OutSession.DungeonName(48, 11);
        string level = OutSession.DungeonLevelText(7);
        string none = OutSession.DungeonName(0, 0);

        // Assert.
        name.ShouldBe("The Unholy Hole");
        level.ShouldBe("Level  7");
        none.ShouldBe("?");
    }
}
