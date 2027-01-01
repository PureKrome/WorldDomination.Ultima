namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The quest log (#164, enhancements 8): one test per quest state, each line a ported game string and nothing else.</summary>
public sealed class QuestLogTests
{
    [Fact]
    public void QuestLog_GivenQuestWordsInTheRecord_ShouldExposeThemInCastleOrder()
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
}
