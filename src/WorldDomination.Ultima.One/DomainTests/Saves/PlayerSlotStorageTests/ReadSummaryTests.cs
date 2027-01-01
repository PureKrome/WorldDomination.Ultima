using WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests;

namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

/// <summary>The read-only save slot decoding (#163): synthetic records only, in temp folders.</summary>
public sealed class ReadSummaryTests : SlotSummaryTestsBase
{
    [Fact]
    public void ReadSummary_GivenEmptyMissingAndMalformedSlots_ShouldMatchTheRosterRules()
    {
        // Arrange.
        var storage = Open();
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), Record());
        File.WriteAllBytes(Path.Combine(Active, "PLAYER3.U1"), new byte[10]);
        File.WriteAllBytes(Path.Combine(Active, "PLAYER4.U1"), new byte[PlayerRecord.Size]);

        // Act.
        var summaries = Enumerable.Range(1, PlayerSlotStorage.SlotCount).Select(storage.ReadSummary).ToList();

        // Assert.
        summaries.Select(summary => summary.State).ShouldBe([SlotState.Usable, SlotState.Empty, SlotState.Unusable, SlotState.Unusable]);
        summaries[0].Character!.Name.ShouldBe("Avatar");
        summaries[0].Modified.ShouldNotBeNull();
        summaries[1].Modified.ShouldBeNull();
        summaries[2].Problem.ShouldBe(storage.ReadSlot(3).Problem);
        summaries[2].Problem.ShouldBe("Invalid save size");
        summaries[3].Problem.ShouldBe("Invalid name");
        summaries[3].Character.ShouldBeNull();
        summaries[3].Modified.ShouldNotBeNull();
    }

    [Fact]
    public void ReadSummary_GivenNoSaveDirectory_ShouldBeEmptyAndCreateNothing()
    {
        // Arrange.
        Directory.CreateDirectory(Install);
        var storage = new PlayerSlotStorage(Active, Install);

        // Act.
        var summary = storage.ReadSummary(2);

        // Assert.
        summary.State.ShouldBe(SlotState.Empty);
        Directory.Exists(Active).ShouldBeFalse();
    }

    [Fact]
    public void ReadSummary_GivenAnExistingSave_ShouldWriteNothingAndLeaveBytesTimestampsAndFolderUnchanged()
    {
        // Arrange.
        var storage = Open();
        string slot = Path.Combine(Active, "PLAYER2.U1");
        byte[] before = Record("Mina");
        File.WriteAllBytes(slot, before);
        var stamp = new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(slot, stamp);
        var listing = Directory.GetFileSystemEntries(Active);

        // Act.
        var summary = storage.ReadSummary(2);
        _ = Enumerable.Range(1, 4).Select(storage.ReadSummary).ToList();

        // Assert.
        File.ReadAllBytes(slot).ShouldBe(before);
        File.GetLastWriteTimeUtc(slot).ShouldBe(stamp);
        Directory.GetFileSystemEntries(Active).ShouldBe(listing);
        summary.Modified.ShouldBe(new DateTimeOffset(stamp));
    }
}
