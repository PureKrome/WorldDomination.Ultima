using static WorldDomination.Ultima.Two.DomainTests.Spells.SpellCastingTests.SpellCastingFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Spells.SpellCastingTests;

public sealed class ReadySpellTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9)]
    public void ReadySpell_GivenAnyDigit_ShouldStoreItAsTheReadiedSpell(int digit)
    {
        var state = Start();

        SpellCasting.ReadySpell(state, digit);

        SpellCasting.ReadiedSpell(state).ShouldBe((byte)digit);
    }

    [Fact]
    public void ReadySpell_GivenTenOrMore_ShouldThrow()
    {
        var state = Start();

        Should.Throw<ArgumentOutOfRangeException>(() => SpellCasting.ReadySpell(state, 10));
    }
}
