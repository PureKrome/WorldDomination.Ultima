using WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotDetailTextTests;

/// <summary>The read-only save slot decoding (#163): synthetic records only, in temp folders.</summary>
public sealed class DetailLinesTests : SlotSummaryTestsBase
{
    [Fact]
    public void DetailLines_GivenAUsableSlot_ShouldListTheGameWordingAndHostLabels()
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
    public void DetailLines_GivenADeadCharacter_ShouldUseTheGamesDeathLineAndKeepOtherStatesShort()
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
    public void DetailLines_GivenAnUnnamedRaceAndClassOrANullSummary_ShouldHandleBlankNamesAndThrowForNull()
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
