using static WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests.SlotSummaryTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests;

/// <summary>The read-only save slot decoding (#163): synthetic records only, in temp folders.</summary>
public sealed class DecodeTests
{
    [Fact]
    public void Decode_GivenAUsableRecord_ShouldReadEveryField()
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

    [Fact]
    public void Decode_GivenAnUnknownRaceAndClassAndNegativeExperience_ShouldHaveNoNamesAndUseSignedDivision()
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
    public void Decode_GivenARecordTheRosterRejects_ShouldRejectIt()
    {
        // Arrange.
        byte[] noName = new byte[PlayerRecord.Size];
        byte[] shortRecord = new byte[100];

        // Act and assert.
        SlotCharacter.Decode(noName).ShouldBeNull();
        SlotCharacter.Decode(shortRecord).ShouldBeNull();
    }
}
