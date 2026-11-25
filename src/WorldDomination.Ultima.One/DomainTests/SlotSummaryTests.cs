using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The read-only save slot decoding (#163): synthetic records only, in temp folders.</summary>
public sealed class SlotSummaryTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("u1-summary-");

    private string Active => Path.Combine(_root.FullName, "Saves");

    private string Install => Path.Combine(_root.FullName, "Install");

    public void Dispose() => _root.Delete(recursive: true);

    private static byte[] Record(string name = "Avatar")
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        Set(bytes, 0x10, 1); // Elf.
        Set(bytes, 0x12, 2); // Wizard.
        Set(bytes, 0x14, 1); // Female.
        Set(bytes, 0x16, 150);
        for (int stat = 0; stat < 6; stat++)
        {
            Set(bytes, 0x18 + 2 * stat, 10 + stat);
        }

        Set(bytes, 0x24, 1234);
        Set(bytes, 0x26, 2999);
        Set(bytes, 0x28, 77);
        Set(bytes, 0x3c, 1); // Quest 1 done.
        Set(bytes, 0x3e, -1); // Quest 2 in progress.
        Set(bytes, 0x40, -1);
        Set(bytes, 0x4e, 2); // Green gem.
        Set(bytes, 0x54, -1); // Skin, never listed.
        Set(bytes, 0x56, 1); // Leather armor.
        Set(bytes, 0x60, -1); // Hands, never listed.
        Set(bytes, 0x62, 1); // Dagger.
        Set(bytes, 0x66, 3); // Axe.
        Set(bytes, 0x80, -1); // Prayer, never listed.
        Set(bytes, 0x82, 5); // Open.
        return bytes;
    }

    private static void Set(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    private PlayerSlotStorage Open()
    {
        Directory.CreateDirectory(Install);
        Directory.CreateDirectory(Active);
        return new PlayerSlotStorage(Active, Install);
    }

    [Fact]
    public void Decode_ReadsEveryFieldOfAUsableRecord()
    {
        // Arrange.
        byte[] bytes = Record();

        // Act.
        var character = SlotCharacter.Decode(bytes)!;

        // Assert.
        character.Name.ShouldBe("Avatar");
        character.Race.ShouldBe("Elf");
        character.Class.ShouldBe("Wizard");
        character.IsFemale.ShouldBeTrue();
        character.HitPoints.ShouldBe(150);
        character.Food.ShouldBe(77);
        character.Experience.ShouldBe(2999);
        character.Level.ShouldBe(3);
        character.Coins.ShouldBe(1234);
        character.CoinParts.ShouldBe((12, 3, 4));
        character.Stats.ShouldBe([10, 11, 12, 13, 14, 15]);
        character.Weapons.ShouldBe([new SlotItem("Dagger", 1), new SlotItem("Axe", 3)]);
        character.Armour.ShouldBe([new SlotItem("Leather armor", 1)]);
        character.Spells.ShouldBe([new SlotItem("Open", 5)]);
        character.Gems.ShouldBe([new SlotItem("Green Gem", 2)]);
        character.Quests.ShouldBe([1, -1, -1, 0, 0, 0, 0, 0]);
        character.QuestsDone.ShouldBe(1);
        character.QuestsInProgress.ShouldBe(2);
        character.IsAlive.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, 10, false)]
    [InlineData(10, 0, false)]
    [InlineData(-1, 10, false)]
    [InlineData(1, 1, true)]
    public void IsAlive_FollowsTheGamesDeathTest(int hitPoints, int food, bool alive)
    {
        // Arrange.
        byte[] bytes = Record();
        Set(bytes, 0x16, hitPoints);
        Set(bytes, 0x28, food);

        // Act.
        var character = SlotCharacter.Decode(bytes)!;

        // Assert.
        character.IsAlive.ShouldBe(alive);
    }

    [Fact]
    public void Decode_UnknownRaceAndClassHaveNoNameAndNegativeExperienceUsesSignedDivision()
    {
        // Arrange.
        byte[] bytes = Record();
        Set(bytes, 0x10, 9);
        Set(bytes, 0x12, -1);
        Set(bytes, 0x14, 0);
        Set(bytes, 0x26, -2500);

        // Act.
        var character = SlotCharacter.Decode(bytes)!;

        // Assert.
        character.Race.ShouldBeNull();
        character.Class.ShouldBeNull();
        character.IsFemale.ShouldBeFalse();
        character.Level.ShouldBe(-1); // IDIV truncates toward zero: -2500 / 1000 + 1.
    }

    [Fact]
    public void Decode_RejectsWhatTheRosterRejects()
    {
        // Arrange.
        byte[] noName = new byte[PlayerRecord.Size];
        byte[] shortRecord = new byte[100];

        // Act and assert.
        SlotCharacter.Decode(noName).ShouldBeNull();
        SlotCharacter.Decode(shortRecord).ShouldBeNull();
    }

    [Fact]
    public void ReadSummary_EmptyMissingAndMalformedSlotsMatchTheRosterRules()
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
    public void ReadSummary_NoSaveDirectory_IsEmptyAndCreatesNothing()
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
    public void ReadSummary_WritesNothing_BytesTimestampsAndFolderAreUnchanged()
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

    [Fact]
    public void DetailText_ListsGameWordingAndHostLabels()
    {
        // Arrange.
        var storage = Open();
        string slot = Path.Combine(Active, "PLAYER1.U1");
        File.WriteAllBytes(slot, Record());
        File.SetLastWriteTimeUtc(slot, new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc));
        var summary = storage.ReadSummary(1);

        // Act.
        string entry = SlotDetailText.ListEntry(summary);
        var lines = SlotDetailText.DetailLines(summary);

        // Assert.
        entry.ShouldBe("1) Avatar  A Level 3 Female Elf Wizard");
        lines.Take(6).ShouldBe(
        [
            "Player: Avatar",
            "A Level 3 Female Elf Wizard",
            "Hits: 150  Food: 77  Exp.: 2999",
            "Gold crowns.. 12  Silver pieces 3  Copper pence. 4",
            "Strength 10  Agility 11  Stamina 12",
            "Charisma 13  Wisdom 14  Intelligence 15"
        ]);
        lines.ShouldContain("Weapons: Dagger 1, Axe 3");
        lines.ShouldContain("Armour: Leather armor 1");
        lines.ShouldContain("Spells: Open 5");
        lines.ShouldContain("Gems: Green Gem 2");
        lines.ShouldContain("Quests: 1 done, 2 in progress");
        lines.ShouldContain("Alive");
        lines.Last().ShouldStartWith("Saved: 2020-05-");
    }

    [Fact]
    public void DetailText_DeadCharacterUsesTheGamesDeathLine_AndOtherStatesAreShort()
    {
        // Arrange.
        var storage = Open();
        byte[] dead = Record("Gone");
        Set(dead, 0x16, 0);
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), dead);
        File.WriteAllBytes(Path.Combine(Active, "PLAYER3.U1"), new byte[3]);

        // Act.
        var deadLines = SlotDetailText.DetailLines(storage.ReadSummary(1));
        var empty = storage.ReadSummary(2);
        var bad = storage.ReadSummary(3);

        // Assert.
        deadLines.ShouldContain("Gone, thou art dead");
        deadLines.ShouldNotContain("Alive");
        SlotDetailText.ListEntry(empty).ShouldBe("2) (empty)");
        SlotDetailText.DetailLines(empty).ShouldBeEmpty();
        SlotDetailText.ListEntry(bad).ShouldBe("3) Unusable: Invalid save size");
        SlotDetailText.DetailLines(bad)[0].ShouldBe("Unusable: Invalid save size");
    }

    [Fact]
    public void DetailText_UnnamedRaceAndClassAndNullSummaryAreHandled()
    {
        // Arrange.
        var storage = Open();
        byte[] odd = Record();
        Set(odd, 0x10, 7);
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), odd);

        // Act.
        var lines = SlotDetailText.DetailLines(storage.ReadSummary(1));

        // Assert.
        lines[1].ShouldBe("A Level 3 Female  Wizard");
        Should.Throw<ArgumentNullException>(() => SlotDetailText.ListEntry(null!));
        Should.Throw<ArgumentNullException>(() => SlotDetailText.DetailLines(null!));
    }
}
