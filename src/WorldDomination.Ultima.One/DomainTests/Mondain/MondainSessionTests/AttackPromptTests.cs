using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class AttackPromptTests
{
    [Fact]
    public void AttackPrompt_GivenTheOpenPrompts_ShouldReadTheTextFromTheExecutable()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(3));

        // Act and assert.
        encounter.AttackPrompt.ShouldBe("Attack with bow: ");
        encounter.CastPrompt.ShouldBe("Cast Magic Missile: ");
        encounter.ReadyPromptFor(null).ShouldBe("Ready Weapon,Armour,Spell:");
        encounter.ReadyPromptFor(MondainEquipment.Armour).ShouldBe("Ready armour: ");
    }
}
