namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

public sealed class ItemNameTests
{
    [Fact]
    public void ItemName_GivenThePortedNameStrings_ShouldMatchTheDosTables()
    {
        // Arrange, act and assert. DS:0d72 and DS:0df8 weapons, 0f04 spells, 0f5c armour, 1dc8 directions.
        MondainArena.ItemName(MondainEquipment.Weapon, 1).ShouldBe("Dagger");
        MondainArena.ItemName(MondainEquipment.Weapon, 15).ShouldBe("Blaster");
        MondainArena.ItemName(MondainEquipment.Weapon, 16).ShouldBeNull();
        MondainArena.WeaponShortName(5).ShouldBe("sword");
        MondainArena.ItemName(MondainEquipment.Spell, 3).ShouldBe("Magic Missile");
        MondainArena.SpellName(7).ShouldBe("Blink");
        MondainArena.ItemName(MondainEquipment.Armour, 2).ShouldBe("Chain mail");
        MondainArena.DirectionName(1).ShouldBe("West");
        MondainArena.DirectionName(4).ShouldBe("South");
        MondainArena.DirectionName(0).ShouldBeNull();
    }
}
