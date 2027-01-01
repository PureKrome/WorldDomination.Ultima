using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaOne.Domain.Saves.SlotSidecarTests;

/// <summary>
/// The launcher edits a slot with the sidecar kept (U1-15, #165): the identity (name and seed word) still matches after the edit, unknown sections and
/// quest history survive, and a sidecar of another character is never altered.
/// </summary>
public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenAddedQuestHistory_ShouldRoundTripThroughItsFile()
    {
        // Arrange.
        var identity = new SlotIdentity("Avatar", 0x1234);
        var sidecar = SlotSidecar.Create(identity);
        sidecar.AddQuestHistory(new QuestHistoryEntry(3, QuestReward.Strength, 7, 100));
        sidecar.AddQuestHistory(new QuestHistoryEntry(4, QuestReward.Gem, 1, 200));

        // Act.
        var status = SlotSidecar.Parse(sidecar.ToUtf8(), identity, out var parsed);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        parsed!.QuestHistory.ShouldBe([new QuestHistoryEntry(3, QuestReward.Strength, 7, 100), new QuestHistoryEntry(4, QuestReward.Gem, 1, 200)]);
        SlotSidecar.Parse(sidecar.ToUtf8(), new SlotIdentity("Avatar", 1), out _).ShouldBe(SidecarStatus.IdentityMismatch);
    }
}
