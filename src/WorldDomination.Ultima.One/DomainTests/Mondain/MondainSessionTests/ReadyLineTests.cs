using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class ReadyLineTests
{
    [Fact]
    public void ReadyLine_GivenTheStatusLabelsAndReadyList_ShouldReadTheExecutableText()
    {
        // Arrange. Weapon 1 is owned.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x60 + 2, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act and assert.
        encounter.HitsLabel.ShouldBe("Hits:");
        encounter.FoodLabel.ShouldBe("Food:");
        encounter.ExperienceLabel.ShouldBe("Exp.:");
        encounter.CoinLabel.ShouldBe("Coin:");
        encounter.ReadyTitle.ShouldBe(" Ready ");
        encounter.ReadyLine(MondainEquipment.Weapon, 1).ShouldBe("b) Dagger");
        encounter.ReadyLine(MondainEquipment.Weapon, 2).ShouldBeNull();
    }
}
